namespace IntE.DriverConnected.Core.Tests;

/// <summary>
/// A SQLite file of the test's own, as the head's file in <c>AppDataDirectory</c> would be.
/// Pooling is off, so no pooled connection holds the file when the test deletes it.
/// </summary>
internal sealed class TemporaryDatabase : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), $"inte-driver-{Guid.NewGuid():N}.db3");

    public string ConnectionString => $"Data Source={Path};Pooling=False";

    public void Dispose()
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
        {
            File.Delete(Path + suffix);
        }
    }
}
