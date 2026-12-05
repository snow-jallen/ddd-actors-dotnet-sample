using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Storage;
using Microsoft.Data.Sqlite;

namespace IntE.DriverConnected.Core.Tests.Storage;

/// <summary>The store against a real SQLite file, created and deleted per test (E.4).</summary>
public sealed class ChargePointStoreTests : IDisposable
{
    private static readonly DateTimeOffset Fetched = new(2027, 3, 15, 14, 5, 0, TimeSpan.Zero);

    private readonly TemporaryDatabase _file = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_a_new_file_then_migrating_brings_it_to_the_current_schema()
    {
        var store = new ChargePointStore(_file.ConnectionString);

        await store.MigrateAsync(Ct);

        (await store.ReadSchemaVersionAsync(Ct)).ShouldBe(2);
        var cached = await store.ReadNearbyAsync(Ct);
        cached.Chargers.ShouldBeEmpty();
        cached.FetchedUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Given_a_fetched_list_then_it_reads_back_with_when_it_was_fetched()
    {
        var store = await MigratedAsync();
        ChargePointSummary[] nearby =
        [
            new("OHM-SLC-0042", "Bus depot, public bays", 40.7612, -111.8905, 1, 2),
            new("OHM-SLC-0043", "Bus depot, fleet bays", 40.7614, -111.8902, 0, 2),
        ];

        await store.ReplaceNearbyAsync(nearby, Fetched, Ct);
        await store.ReplaceNearbyAsync([nearby[0]], Fetched.AddMinutes(10), Ct);

        var cached = await store.ReadNearbyAsync(Ct);
        cached.Chargers.ShouldBe([nearby[0]]);
        cached.FetchedUtc.ShouldBe(Fetched.AddMinutes(10));
    }

    [Fact]
    public async Task Given_a_version_1_file_then_migrating_drops_the_cache_and_adds_favourites()
    {
        await CreateVersion1FileAsync();
        var store = new ChargePointStore(_file.ConnectionString);

        await store.MigrateAsync(Ct);

        (await store.ReadSchemaVersionAsync(Ct)).ShouldBe(2);
        (await store.ReadNearbyAsync(Ct)).Chargers.ShouldBeEmpty();
        await store.AddFavouriteAsync("OHM-SLC-0042", Fetched, Ct);
        (await store.ReadFavouritesAsync(Ct)).ShouldBe(["OHM-SLC-0042"]);
    }

    [Fact]
    public async Task Given_a_current_file_then_migrating_again_changes_nothing()
    {
        var store = await MigratedAsync();
        await store.AddFavouriteAsync("OHM-SLC-0042", Fetched, Ct);
        await store.ReplaceNearbyAsync(
            [new("OHM-SLC-0042", "Bus depot, public bays", 40.7612, -111.8905, 1, 2)], Fetched, Ct);

        await store.MigrateAsync(Ct);

        (await store.ReadFavouritesAsync(Ct)).ShouldBe(["OHM-SLC-0042"]);
        (await store.ReadNearbyAsync(Ct)).Chargers.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Given_a_file_from_a_newer_app_then_migrating_refuses_to_touch_it()
    {
        await using (var connection = new SqliteConnection(_file.ConnectionString))
        {
            await connection.OpenAsync(Ct);
            await using var newer = connection.CreateCommand();
            newer.CommandText = "PRAGMA user_version = 3;";
            await newer.ExecuteNonQueryAsync(Ct);
        }

        var refused = await Should.ThrowAsync<InvalidOperationException>(
            () => new ChargePointStore(_file.ConnectionString).MigrateAsync(Ct));

        refused.Message.ShouldBe("The file is at schema 3; this app knows 2.");
    }

    public void Dispose() => _file.Dispose();

    private async Task<ChargePointStore> MigratedAsync()
    {
        var store = new ChargePointStore(_file.ConnectionString);
        await store.MigrateAsync(Ct);
        return store;
    }

    /// <summary>The file as the app's first release left it: one cached row, schema 1.</summary>
    private async Task CreateVersion1FileAsync()
    {
        await using var connection = new SqliteConnection(_file.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var create = connection.CreateCommand();
        create.CommandText = """
            CREATE TABLE nearby_charge_point (
                id TEXT PRIMARY KEY, name TEXT NOT NULL, latitude REAL NOT NULL,
                longitude REAL NOT NULL, available INTEGER NOT NULL, fetched_utc TEXT NOT NULL);
            INSERT INTO nearby_charge_point VALUES
                ('OHM-SLC-0042', 'Bus depot', 40.7612, -111.8905, 1, '2027-03-01T08:00:00Z');
            PRAGMA user_version = 1;
            """;
        await create.ExecuteNonQueryAsync(Ct);
    }
}
