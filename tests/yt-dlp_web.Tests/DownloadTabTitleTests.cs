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
    public void NoActiveAndNoLastRunIsTheDefaultTitle()
    {
        Assert.Equal(DownloadTabTitle.DefaultTitle, DownloadTabTitle.Title([]));
        Assert.Equal("YT-DLP Web | Download", DownloadTabTitle.DefaultTitle);
        Assert.Equal(DownloadTabTitle.DefaultTitle,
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

    [Theory]
    [InlineData(5, 1, 0, "5 finished, 1 failed")]
    [InlineData(1, 0, 0, "1 finished")]
    [InlineData(0, 2, 0, "2 failed")]
    [InlineData(0, 0, 3, "3 cancelled")]
    [InlineData(2, 1, 1, "2 finished, 1 failed, 1 cancelled")]
    [InlineData(0, 0, 0, "No downloads finished")]
    public void BatchSummaryText(int finished, int failed, int cancelled, string expected) =>
        Assert.Equal(expected, DownloadTabTitle.BatchSummary(finished, failed, cancelled));

    [Fact]
    public void BatchSummaryDefaultsToFiveFinishedOneFailed() =>
        Assert.Equal("5 finished, 1 failed", DownloadTabTitle.BatchSummary(5, 1));

    [Theory]
    [InlineData(DownloadJobState.Done, "Finished")]
    [InlineData(DownloadJobState.Failed, "Failed")]
    public void SingleNotificationIsTitlePlusOutcome(DownloadJobState state, string body)
    {
        var (title, text) = DownloadTabTitle.SingleNotification("A Real Title", state);
        Assert.Equal("A Real Title", title);
        Assert.Equal(body, text);
    }

    [Fact]
    public void SingleNotificationFallsBackToDownloadName()
    {
        Assert.Equal(("Download", "Finished"),
            DownloadTabTitle.SingleNotification("  ", DownloadJobState.Done));
    }

    [Fact]
    public void BatchNotificationIsOneSummaryText()
    {
        var (title, body) = DownloadTabTitle.BatchNotification(5, 1);
        Assert.Equal("Downloads complete", title);
        Assert.Equal("5 finished, 1 failed", body);
    }
}
