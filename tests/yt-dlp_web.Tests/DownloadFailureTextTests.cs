using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public sealed class DownloadFailureTextTests
{
    [Fact]
    public void SingleUrlFailureKeepsThePlainMessage()
    {
        Assert.Equal("Download failed.", DownloadFailureText.For(false, "clip.mp4", "https://example.com/v", "Download failed."));
    }

    [Theory]
    [InlineData("clip.mp4", "https://example.com/v", "clip.mp4 — Download failed.")]
    [InlineData(null, "https://example.com/v", "https://example.com/v — Download failed.")]
    [InlineData("clip.mp4", null, "clip.mp4 — Download failed.")]
    public void BatchFailureNamesTheTitleOrUrl(string? title, string? url, string expected)
    {
        Assert.Equal(expected, DownloadFailureText.For(true, title, url, "Download failed."));
    }

    [Fact]
    public void BatchFailureWithoutAnyLabelKeepsThePlainMessage()
    {
        Assert.Equal("Download failed.", DownloadFailureText.For(true, null, " ", "Download failed."));
    }
}
