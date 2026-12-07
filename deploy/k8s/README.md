# Ohmline on Kubernetes

*Section 21.6. What happens during a rolling update is section 21.7.*

| Path | What it is |
|---|---|
| `crds/akka-leases.yaml` | The `leases.akka.io` CRD the split-brain resolver's lease needs. Once per Kubernetes cluster, by its administrator. |
| `base/` | Everything an environment shares: namespace, service account and role, settings, the migrator job, the node, gateway and Billing deployments and services, the headless service of the Akka.NET cluster, disruption budgets. |
| `overlays/dev/` | One pod of each, namespace `ohmline-dev`. |
| `overlays/prod/` | Three nodes and two gateways, namespace `ohmline`, the released image tags. |

## How the cluster forms

The node and gateway pods carry the label `akka-cluster: ohmline` and run with
`OHMLINE_KUBERNETES=true` (`base/configmap.yaml`). Each node then:

1. binds Akka.Remote on `0.0.0.0:4053` and advertises its pod IP (`status.podIP`);
2. starts Akka.Management's HTTP endpoint on port 8558;
3. asks the Kubernetes API for the pods labelled `akka-cluster=ohmline`, which its service
   account may list (`base/rbac.yaml`);
4. probes each of them on port 8558: if one is already a member, it joins that cluster; if none
   is, and it has found at least `Ohmline__Kubernetes__RequiredContactPoints` of them, the pod with
   the lowest address forms a new cluster and the others join it.

A pod is ready only once it is an Up member and reaches its database (`/health/ready`). The
headless service `ohmline-akka` publishes not-ready addresses, so pods can find each other before
any of them is ready.

When the cluster splits, the side that takes the lease `ohmline-akka-sbr` (lease-majority) stays
up and the other downs itself; Kubernetes restarts its pods, which join again.

## Images

The manifests run the published images `ghcr.io/snowse/ohmline/{node,gateway,billing,migrator}`:
the base names `0.9.0`, and both overlays pin the current release, `1.0.0`. To run images you
built yourself, publish them to a registry your cluster can pull from (section 21.5 pushes to
`ghcr.io` under the repository's owner; Interlude D uses Azure Container Registry) and point
the overlay at them:

```bash
cd deploy/k8s/overlays/prod
kustomize edit set image ghcr.io/snowse/ohmline/node=<registry>/ohmline/node:<tag>
# and the same for gateway, billing and migrator
```

## Before the first apply

**Size.** The pods request CPU, and a pod that fits on no node stays `Pending`. The prod
overlay requests about 2.2 vCPU (three nodes at 500m, two gateways at 250m, two Billing pods at
100m) plus 100m for the migrator job, more than two 2-vCPU machines have left once the
cluster's own pods are placed. On AKS, use three `Standard_D2s_v5` nodes. The dev overlay
(about 0.95 vCPU) fits on one.

**Namespace.** The prod overlay deploys to `ohmline` and the dev overlay to `ohmline-dev`; the
secrets below must be in the namespace you apply to.

```bash
NS=ohmline            # or ohmline-dev for the dev overlay
kubectl apply -f deploy/k8s/crds/akka-leases.yaml       # once per Kubernetes cluster
kubectl create namespace $NS
```

**Database roles.** Five kinds of login, each with only what it needs (section 20.8):

| Role | Can | Used by |
|---|---|---|
| your server's admin | `CREATEDB`, `CREATEROLE` (on Azure Database for PostgreSQL, the admin you created the server with) | you, once, below |
| `ohmline_owner`, `billing_owner` | log in; own its database and change its schema | the migrator job (`ohmline-db-owner`) |
| `ohmline_app`, `billing_app` | not log in; read and write rows | group roles the migrator grants to on every run |
| `ohmline_node`, `billing_svc` | log in as a member of the group role | the node and gateway, and Billing (`ohmline-db`) |

As the admin, before the first deploy, in `psql` connected to the `postgres` database:

```sql
CREATE ROLE ohmline_owner LOGIN PASSWORD '...';
CREATE ROLE billing_owner LOGIN PASSWORD '...';
-- PostgreSQL 16 and later: only a member of a role may give it a database.
GRANT ohmline_owner, billing_owner TO CURRENT_USER;
CREATE DATABASE ohmline OWNER ohmline_owner;
CREATE DATABASE billing OWNER billing_owner;
-- The grants script would create the group roles itself, but only a role with CREATEROLE may;
-- creating them here keeps that privilege away from the owners and lets the logins join them.
CREATE ROLE ohmline_app NOLOGIN;
CREATE ROLE billing_app NOLOGIN;
CREATE ROLE ohmline_node LOGIN PASSWORD '...' IN ROLE ohmline_app;
CREATE ROLE billing_svc LOGIN PASSWORD '...' IN ROLE billing_app;
-- Each database's public schema, where DbUp keeps schemaversions and the node its journal,
-- must belong to the database's owner. Azure leaves it with azure_pg_admin, and the migrator
-- then fails with 42501, permission denied for schema public.
\connect ohmline
ALTER SCHEMA public OWNER TO ohmline_owner;
\connect billing
ALTER SCHEMA public OWNER TO billing_owner;
```

The migrator applies the scripts and then the grants. The group roles cannot log in, so a
connection string must name `ohmline_node` or `billing_svc`, never `ohmline_app` or
`billing_app`:

```bash
kubectl -n $NS create secret generic ohmline-db \
  --from-literal=ohmline='Host=...;Database=ohmline;Username=ohmline_node;Password=...;SSL Mode=Require' \
  --from-literal=billing='Host=...;Database=billing;Username=billing_svc;Password=...;SSL Mode=Require'
kubectl -n $NS create secret generic ohmline-db-owner \
  --from-literal=ohmline='Host=...;Database=ohmline;Username=ohmline_owner;Password=...;SSL Mode=Require' \
  --from-literal=billing='Host=...;Database=billing;Username=billing_owner;Password=...;SSL Mode=Require'
```

Drop `SSL Mode=Require` for a PostgreSQL without TLS, such as one running in the cluster.

## Apply

```bash
kubectl kustomize deploy/k8s/overlays/prod               # what would be applied
kubectl apply -k deploy/k8s/overlays/prod
kubectl -n ohmline wait --for=condition=complete job/migrator --timeout=5m
kubectl -n ohmline rollout status deployment/node
```

Until the migrator has finished, the node and Billing are running but not ready: their
readiness checks need their tables and a login that works. (Billing's check is new after
1.0.0; a 1.0.0 Billing reports ready regardless.) `kubectl -n ohmline logs job/migrator` says
why a migration failed. A pod that stays unready after the job completes usually has a wrong
password or the wrong user in `ohmline-db`.

Both overlays render with `kubectl kustomize` (kubectl v1.34.1) and validate with
`kubeconform -strict` against Kubernetes 1.34. The dev and prod overlays were applied to a
three-node AKS cluster (Kubernetes 1.36.5, `Standard_D2s_v5`) in December 2026, with the
published 1.0.0 images and Azure Database for PostgreSQL 18 set up as above: the prod overlay
formed a five-member cluster and served the API, and the application logins were refused
`CREATE TABLE`.
