using System.Globalization;
using IntE.DriverConnected.Core.Api;
using Microsoft.Data.Sqlite;

namespace IntE.DriverConnected.Core.Storage;

/// <summary>
/// The phone's own SQLite file (section E.4): a cached copy of the last nearby list, which the
/// app may drop at any time, and the driver's favourites, which only this phone holds. The head
/// passes the connection string, so the library never touches MAUI.
/// </summary>
public sealed class ChargePointStore(string connectionString)
{
    /// <summary>The schema this build knows, kept in the file as <c>user_version</c>.</summary>
    public static int SchemaVersion => Migrations.Length;

    private static readonly string[] Migrations =
    [
        // 1: the cached nearby list, and when it was fetched.
        """
        CREATE TABLE nearby_charge_point (
            id TEXT PRIMARY KEY, name TEXT NOT NULL, latitude REAL NOT NULL,
            longitude REAL NOT NULL, available INTEGER NOT NULL, fetched_utc TEXT NOT NULL);
        """,
        // 2: the cache gains each charge point's connector count. A cache is a copy, so it is
        // dropped and fetched again. Favourites are the driver's: later versions must ALTER
        // this table and keep its rows, never drop it.
        """
        DROP TABLE nearby_charge_point;
        CREATE TABLE nearby_charge_point (
            id TEXT PRIMARY KEY, name TEXT NOT NULL, latitude REAL NOT NULL,
            longitude REAL NOT NULL, available INTEGER NOT NULL, connectors INTEGER NOT NULL,
            fetched_utc TEXT NOT NULL);
        CREATE TABLE favourite (charge_point_id TEXT PRIMARY KEY, added_utc TEXT NOT NULL);
        """,
    ];

    /// <summary>Brings the file to <see cref="SchemaVersion"/>, one step per transaction.</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        var version = await UserVersionAsync(connection, cancellationToken);
        if (version > SchemaVersion)
        {
            throw new InvalidOperationException(
                $"The file is at schema {version}; this app knows {SchemaVersion}.");
        }

        for (var next = version + 1; next <= SchemaVersion; next++)
        {
            await using var step = connection.BeginTransaction();
            await using var migrate = connection.CreateCommand();
            migrate.Transaction = step;
            migrate.CommandText = $"{Migrations[next - 1]} PRAGMA user_version = {next};";
            await migrate.ExecuteNonQueryAsync(cancellationToken);
            await step.CommitAsync(cancellationToken);
        }
    }

    public async Task<int> ReadSchemaVersionAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        return await UserVersionAsync(connection, cancellationToken);
    }

    /// <summary>Replaces the cached list with what the server just answered.</summary>
    public async Task ReplaceNearbyAsync(
        IReadOnlyList<ChargePointSummary> chargers,
        DateTimeOffset fetched,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var replace = connection.BeginTransaction();
        await using (var clear = connection.CreateCommand())
        {
            clear.Transaction = replace;
            clear.CommandText = "DELETE FROM nearby_charge_point;";
            await clear.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var charger in chargers)
        {
            await using var insert = connection.CreateCommand();
            insert.Transaction = replace;
            insert.CommandText = """
                INSERT INTO nearby_charge_point
                    (id, name, latitude, longitude, available, connectors, fetched_utc)
                VALUES ($id, $name, $lat, $lon, $available, $connectors, $fetched);
                """;
            insert.Parameters.AddWithValue("$id", charger.Id);
            insert.Parameters.AddWithValue("$name", charger.Name);
            insert.Parameters.AddWithValue("$lat", charger.Latitude);
            insert.Parameters.AddWithValue("$lon", charger.Longitude);
            insert.Parameters.AddWithValue("$available", charger.AvailableConnectors);
            insert.Parameters.AddWithValue("$connectors", charger.Connectors);
            insert.Parameters.AddWithValue("$fetched", fetched.UtcDateTime.ToString("O"));
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }

        await replace.CommitAsync(cancellationToken);
    }

    /// <summary>The cached list and when it was fetched: empty and null before any fetch.</summary>
    public async Task<CachedChargers> ReadNearbyAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var select = connection.CreateCommand();
        select.CommandText = """
            SELECT id, name, latitude, longitude, available, connectors, fetched_utc
            FROM nearby_charge_point ORDER BY id;
            """;
        var chargers = new List<ChargePointSummary>();
        DateTimeOffset? fetched = null;
        await using var rows = await select.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken))
        {
            chargers.Add(new ChargePointSummary(
                rows.GetString(0),
                rows.GetString(1),
                rows.GetDouble(2),
                rows.GetDouble(3),
                rows.GetInt32(4),
                rows.GetInt32(5)));
            fetched = DateTimeOffset.Parse(rows.GetString(6), CultureInfo.InvariantCulture);
        }

        return new CachedChargers(chargers, fetched);
    }

    public async Task AddFavouriteAsync(
        string chargePointId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT OR IGNORE INTO favourite (charge_point_id, added_utc) VALUES ($id, $added);
            """;
        insert.Parameters.AddWithValue("$id", chargePointId);
        insert.Parameters.AddWithValue("$added", now.UtcDateTime.ToString("O"));
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task RemoveFavouriteAsync(
        string chargePointId, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var delete = connection.CreateCommand();
        delete.CommandText = "DELETE FROM favourite WHERE charge_point_id = $id;";
        delete.Parameters.AddWithValue("$id", chargePointId);
        await delete.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> ReadFavouritesAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var select = connection.CreateCommand();
        select.CommandText = "SELECT charge_point_id FROM favourite;";
        var favourites = new HashSet<string>();
        await using var rows = await select.ExecuteReaderAsync(cancellationToken);
        while (await rows.ReadAsync(cancellationToken))
        {
            favourites.Add(rows.GetString(0));
        }

        return favourites;
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static async Task<int> UserVersionAsync(
        SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var read = connection.CreateCommand();
        read.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(
            await read.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }
}

/// <summary>What the phone last saw, and when; null <c>FetchedUtc</c> before any fetch.</summary>
public sealed record CachedChargers(
    IReadOnlyList<ChargePointSummary> Chargers, DateTimeOffset? FetchedUtc);
