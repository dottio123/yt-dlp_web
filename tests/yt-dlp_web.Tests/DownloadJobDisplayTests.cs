using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadJobDisplayTests
{
    [Theory]
    [InlineData(DownloadJobState.Queued, null, "https://example.com/watch?v=1", null, "https://example.com/watch?v=1")]
    [InlineData(DownloadJobState.Downloading, null, "https://example.com/watch?v=1", null, "https://example.com/watch?v=1")]
    [InlineData(DownloadJobState.Queued, "A Real Title", "https://example.com/watch?v=1", null, "A Real Title")]
    [InlineData(DownloadJobState.Downloading, "A Real Title", "https://example.com/watch?v=1", null, "A Real Title")]
    [InlineData(DownloadJobState.Downloading, "  Padded Title  ", "https://example.com", null, "Padded Title")]
    [InlineData(DownloadJobState.Downloading, "", "https://example.com", null, "https://example.com")]
    [InlineData(DownloadJobState.Done, null, "https://example.com", "/dl/A Real Title.mp4", "A Real Title.mp4")]
    [InlineData(DownloadJobState.Done, "A Real Title", "https://example.com", "/dl/file name.mkv", "file name.mkv")]
    [InlineData(DownloadJobState.Queued, null, "", null, "Download")]
    [InlineData(DownloadJobState.Downloading, null, "   ", null, "Download")]
    public void TitlePrefersFileNameThenMediaTitleThenUrl(DownloadJobState state, string? title, string? url, string? file, string expected) =>
        Assert.Equal(expected, DownloadJobDisplay.Title(state, title, url, file));

    [Theory]
    [InlineData("A Real Title", "https://example.com/watch?v=1", "https://example.com/watch?v=1")]
    [InlineData(null, "https://example.com", "https://example.com")]
    [InlineData("A Real Title", null, "A Real Title")]
    [InlineData(null, null, "Download")]
    public void TooltipIsTheUrlSoTheUserCanStillCopyIt(string? title, string? url, string expected) =>
        Assert.Equal(expected, DownloadJobDisplay.Tooltip(title, url));
}
