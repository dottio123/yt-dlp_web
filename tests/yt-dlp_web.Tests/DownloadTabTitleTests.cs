using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadTabTitleTests
{
    private static DownloadJobSnapshot Job(DownloadJobState state, double? percent = null, string? title = null) =>
        new(
            Guid.NewGuid().ToString("N"),
            "https://example.com/watch?v=1",
            title,
            state,
            percent is { } value ? new DownloadProgressUpdate { Percent = value } : null,
            null,
            null,
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch);

    [Fact]
    public void SingleDownloadingTitleShowsPercent() =>
        Assert.Equal("42% · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Downloading, 42)]));

    [Fact]
    public void MultiTitleCountsQueuedButExcludesThemFromTheAverage() =>
        // (50 + 34) / 2 = 42; the queued job counts toward "3 downloading" only.
        Assert.Equal("3 downloading · 42% · YT-DLP Web",
            DownloadTabTitle.Title([
                Job(DownloadJobState.Downloading, 50),
                Job(DownloadJobState.Downloading, 34),
                Job(DownloadJobState.Queued)
            ]));

    [Fact]
    public void ActiveTitleWithoutReportedProgressOmitsPercent()
    {
        Assert.Equal("Downloading · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Downloading)]));
        Assert.Equal("Downloading · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Downloading, 0)]));
        Assert.Equal("2 downloading · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Queued), Job(DownloadJobState.Downloading)]));
    }

    [Fact]
    public void DoneEndStateTitle() =>
        Assert.Equal("✓ Done · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Done)], lastRunFailed: false));

    [Fact]
    public void FailedEndStateTitle() =>
        Assert.Equal("✕ Failed · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Failed)], lastRunFailed: true));

    [Fact]
    public void NoActiveAndNoLastRunIsTheNormalTitle()
    {
        Assert.Equal("YT-DLP Web | Download", DownloadTabTitle.Title([]));
        Assert.Equal("YT-DLP Web | Download",
            DownloadTabTitle.Title([Job(DownloadJobState.Done)]));
    }

    [Fact]
    public void PercentIsClampedAndAveraged() =>
        // 150 clamps to 100 before averaging: (100 + 50) / 2 = 75.
        Assert.Equal("2 downloading · 75% · YT-DLP Web",
            DownloadTabTitle.Title([
                Job(DownloadJobState.Downloading, 150),
                Job(DownloadJobState.Downloading, 50)
            ]));

}
