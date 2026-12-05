using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class HealthCheckServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "yt_dlp_web_health_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Check_ReturnsHealthyAndRemovesProbeFile()
    {
        var downloads = Path.Combine(_root, "downloads");
        var executable = Path.Combine(_root, "yt-dlp");
        Directory.CreateDirectory(downloads);
        File.WriteAllText(executable, "stub");

        var failed = new HealthCheckService(downloads, new YtDlpOptions { ExecutablePath = executable }).Check();

        Assert.Empty(failed);
        Assert.Empty(Directory.GetFiles(downloads));
    }

    [Fact]
    public void Check_ReportsMissingDownloadsAndExecutable()
    {
        var failed = new HealthCheckService(
            Path.Combine(_root, "missing-downloads"),
            new YtDlpOptions { ExecutablePath = Path.Combine(_root, "missing-yt-dlp") }).Check();

        Assert.Equal(new[] { "downloads", "yt-dlp" }, failed);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
