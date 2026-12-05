namespace IntD.Api.Tests;

/// <summary>The manifests probe the paths the app maps: a renamed endpoint fails here.</summary>
public sealed class ManifestTests
{
    private static readonly string Deployment = File.ReadAllText(
        Path.Combine(FindRoot(), "k8s", "base", "deployment.yaml"));

    [Theory]
    [InlineData("livenessProbe:", ServiceDefaults.AlivePath)]
    [InlineData("readinessProbe:", ServiceDefaults.HealthPath)]
    public void Given_the_base_deployment_then_each_probe_targets_its_endpoint(
        string probe, string path)
    {
        var lines = Deployment.Split('\n');
        var start = Array.FindIndex(lines, line => line.Trim() == probe);
        start.ShouldBeGreaterThan(-1, $"{probe} is missing");

        var httpGet = lines.Skip(start + 1).First(line => line.Contains("httpGet:"));

        httpGet.ShouldContain($"path: {path},");
    }

    /// <summary>learn/IntD.Cloud, found by walking up from the test's output folder.</summary>
    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "IntD.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("IntD.slnx not found");
    }
}
