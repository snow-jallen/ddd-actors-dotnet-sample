using Azure.Identity;

namespace IntD.Api;

/// <summary>
/// Key Vault as one more configuration source (section D.7). Every secret becomes a setting,
/// with "--" in its name read as ":": the secret StatusFeed--ApiKey is StatusFeed:ApiKey.
/// </summary>
public static class KeyVaultConfiguration
{
    /// <summary>
    /// The vault, for example https://ohmline-kv.vault.azure.net/. The aks overlay sets it as
    /// KeyVault__Uri. Nothing sets it on a laptop, where the same settings come from user
    /// secrets or environment variables, and the vault is never called.
    /// </summary>
    public const string VaultUriKey = "KeyVault:Uri";

    extension(IHostApplicationBuilder builder)
    {
        public IHostApplicationBuilder AddKeyVaultIfConfigured()
        {
            if (builder.Configuration[VaultUriKey] is not { Length: > 0 } vaultUri)
            {
                return builder;
            }

            // On AKS, DefaultAzureCredential finds the workload identity the webhook put in the
            // pod: AZURE_CLIENT_ID, AZURE_TENANT_ID and AZURE_FEDERATED_TOKEN_FILE (section D.6).
            // The secrets are read once, here, at startup, and kept for the life of the process.
            builder.Configuration.AddAzureKeyVault(new Uri(vaultUri), new DefaultAzureCredential());
            return builder;
        }
    }
}
