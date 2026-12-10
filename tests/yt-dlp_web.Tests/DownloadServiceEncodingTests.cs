using System.Text;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadServiceEncodingTests
{
    [Fact]
    public void CreateProcessStartInfoForcesUtf8OutputAndPythonIoEncoding()
    {
        var psi = DownloadService.CreateProcessStartInfo(
            "yt-dlp", ["--encoding", "utf-8", "--", "https://example.com"], denoPath: null);

        Assert.Equal("yt-dlp", psi.FileName);
        Assert.False(psi.UseShellExecute);
        Assert.True(psi.RedirectStandardOutput);
        Assert.True(psi.RedirectStandardError);
        Assert.Equal(Encoding.UTF8.CodePage, psi.StandardOutputEncoding!.CodePage);
        Assert.Equal(Encoding.UTF8.CodePage, psi.StandardErrorEncoding!.CodePage);
        Assert.Equal("utf-8", psi.Environment["PYTHONIOENCODING"]);
        Assert.Equal(new[] { "--encoding", "utf-8", "--", "https://example.com" }, psi.ArgumentList);
    }

    [Fact]
    public void CreateProcessStartInfoPrependsDenoDirectoryToPath()
    {
        var denoDir = Path.Combine(Path.GetTempPath(), "ytdlp-deno-" + Guid.NewGuid().ToString("N"));
        var psi = DownloadService.CreateProcessStartInfo(
            "yt-dlp", [], Path.Combine(denoDir, "deno"));

        Assert.StartsWith(denoDir + Path.PathSeparator, psi.Environment["PATH"]);
    }
}
