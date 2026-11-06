using Akka.Actor;
using Akka.Serialization;
using Akka.Serialization.V2;

namespace Ch21.SerializationV2.Tests;

/// <summary>The messages the second serializer handles.</summary>
public interface IChargerMessage;

/// <summary>
/// A command to a charger: a closed hierarchy, as ADR 0003 prescribes for anything told. The
/// generator reconstructs each leaf from its own constructor, so the leaves declare every
/// <see cref="AkkaFieldAttribute"/> and the base declares the shared member abstract, unlike
/// section 3.4's positional <c>ChargerCommand(string ChargePointId)</c>.
/// </summary>
public closed record ChargerCommand : IChargerMessage
{
    public abstract string ChargePointId { get; init; }
}

/// <summary>Stop a session remotely.</summary>
[AkkaSerializable(Manifest = "learn.remote-stop.v1")]
public sealed record RemoteStop(
    [property: AkkaField(0)] string ChargePointId,
    [property: AkkaField(1)] string SessionId) : ChargerCommand;

/// <summary>Reboot the charger.</summary>
[AkkaSerializable(Manifest = "learn.reset.v1")]
public sealed record Reset(
    [property: AkkaField(0)] string ChargePointId,
    [property: AkkaField(1)] bool Hard) : ChargerCommand;

/// <summary>
/// A message with a field typed as the closed base. The generator treats the field as a union
/// over the hierarchy's <see cref="AkkaSerializableAttribute"/> leaves and writes the leaf's
/// manifest with it.
/// </summary>
[AkkaSerializable(Manifest = "learn.command-sent.v1")]
public sealed record CommandSent(
    [property: AkkaField(0)] string CorrelationId,
    [property: AkkaField(1)] ChargerCommand Command) : IChargerMessage;

/// <summary>
/// The generated serializer for every <see cref="IChargerMessage"/>. The protocol type must be an
/// interface (AKKASG033), so the closed base implements one. A demonstration id from Ohmline's
/// reserved range (9105 to 9199), never bound in a node.
/// </summary>
[AkkaSerializer<IChargerMessage>("learn-charger-commands", 9198)]
public sealed partial class ChargerCommandSerializer : AkkaSerializer
{
    public static partial SerializerDetails CreateSerializerDetails(ExtendedActorSystem system);
}
