using Akka.Actor;
using Akka.Actor.Setup;
using Akka.Serialization;

namespace Ch21.SerializationV2.Tests;

/// <summary>Akka.Serialization.V2 and a C# 15 closed record hierarchy (section 21.10).</summary>
public sealed class ClosedHierarchyTests : IAsyncLifetime
{
    private readonly ActorSystem _system = ActorSystem.Create(
        "v2-closed",
        ActorSystemSetup.Create(SerializationSetup.Create(system =>
            [ChargerCommandSerializer.CreateSerializerDetails(system)])));

    public static TheoryData<string, string> Leaves => new()
    {
        { "remote stop", "learn.remote-stop.v1" },
        { "reset", "learn.reset.v1" },
    };

    public static TheoryData<string> LeafNames => ["remote stop", "reset"];

    [Theory]
    [MemberData(nameof(Leaves))]
    public void Given_a_leaf_held_as_its_closed_base_then_it_round_trips_under_its_own_manifest(
        string leaf, string manifest)
    {
        var command = Command(leaf);

        var serializer = _system.Serialization.FindSerializerFor(command);
        var back = RoundTrip(command);

        serializer.Identifier.ShouldBe(9198);
        Serialization.ManifestFor(serializer, command).ShouldBe(manifest);
        back.ShouldBe(command);
    }

    [Theory]
    [MemberData(nameof(LeafNames))]
    public void Given_a_field_typed_as_the_closed_base_then_the_leaf_survives(string leaf)
    {
        var sent = new CommandSent("019a4f6e-1c40-7a51-8e2f-3b1d00000002", Command(leaf));

        var back = RoundTrip(sent).ShouldBeOfType<CommandSent>();

        back.ShouldBe(sent);
        back.Command.GetType().ShouldBe(sent.Command.GetType());
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() =>
        await _system.Terminate().WaitAsync(TestContext.Current.CancellationToken);

    private static ChargerCommand Command(string leaf) => leaf == "remote stop"
        ? new RemoteStop("OHM-SLC-0042", "session-a")
        : new Reset("OHM-SLC-0042", Hard: true);

    private object RoundTrip(object message)
    {
        var serializer = _system.Serialization.FindSerializerFor(message);
        var bytes = serializer.ToBinary(message);
        var manifest = Serialization.ManifestFor(serializer, message);
        return _system.Serialization.Deserialize(bytes, serializer.Identifier, manifest);
    }
}
