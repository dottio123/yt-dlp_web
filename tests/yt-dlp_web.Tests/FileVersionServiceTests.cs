using Microsoft.Extensions.FileProviders;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class FileVersionServiceTests
{
    [Fact]
    public void Version_ReturnsHashForExistingFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "yt-dlp_fvs_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "app.css"), "body { }");
            var provider = new PhysicalFileProvider(dir);
            var service = new FileVersionService(provider);

            var version = service.Version("app.css");

            Assert.Matches("^[0-9A-F]{8}$", version);
            var url = $"/app.css?v={version}";
            Assert.Contains($"?v={version}", url);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Version_ReturnsZeroForMissingFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "yt-dlp_fvs_missing_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var provider = new PhysicalFileProvider(dir);
            var service = new FileVersionService(provider);

            var version = service.Version("missing.css");

            Assert.Equal("0", version);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Version_CachesResult()
    {
        var dir = Path.Combine(Path.GetTempPath(), "yt-dlp_fvs_cache_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "app.css"), "body { }");
            var provider = new PhysicalFileProvider(dir);
            var service = new FileVersionService(provider);

            var v1 = service.Version("app.css");
            var v2 = service.Version("app.css");

            Assert.Equal(v1, v2);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Version_ReturnsEmptyForNullOrEmptyPath()
    {
        var service = new FileVersionService(new PhysicalFileProvider(Path.GetTempPath()));

        Assert.Equal(string.Empty, service.Version(null!));
        Assert.Equal(string.Empty, service.Version(string.Empty));
    }
}
