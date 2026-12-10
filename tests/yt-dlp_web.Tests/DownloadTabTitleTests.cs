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
    public void BatchTitleIsRunBasedWithQueuedCountingZero() =>
        // (50 + 34 + 0) / 3 = 28; nothing finished yet.
        Assert.Equal("0 of 3 · 28% · YT-DLP Web",
            DownloadTabTitle.Title([
                Job(DownloadJobState.Downloading, 50),
                Job(DownloadJobState.Downloading, 34),
                Job(DownloadJobState.Queued)
            ]));

    [Fact]
    public void BatchPercentDoesNotResetWhenAJobFinishes() =>
        // Finished counts 100: (100 + 10) / 2 = 55, not the second job's own 10%.
        Assert.Equal("1 of 2 · 55% · YT-DLP Web",
            DownloadTabTitle.Title([
                Job(DownloadJobState.Done),
                Job(DownloadJobState.Downloading, 10)
            ]));

    [Fact]
    public void BatchTitleUsesCallerSuppliedRunProgress() =>
        // The tracker remembers jobs that left the snapshot (cleared mid-run), so the
        // title can show a finished job the list no longer contains.
        Assert.Equal("1 of 3 · 50% · YT-DLP Web",
            DownloadTabTitle.Title(
                [Job(DownloadJobState.Downloading, 50)],
                runProgress: new DownloadRunProgressInfo(3, 1, 50)));

    [Fact]
    public void ActiveTitleWithoutReportedProgressOmitsPercent()
    {
        Assert.Equal("Downloading · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Downloading)]));
        Assert.Equal("Downloading · YT-DLP Web",
            DownloadTabTitle.Title([Job(DownloadJobState.Downloading, 0)]));
        Assert.Equal("0 of 2 · 0% · YT-DLP Web",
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
    public void HasChangedDetectsOnlyRealTitleChanges()
    {
        // Home pushes the title to document.title only when this reports a change:
        // first send, a different percent, and clearing the end mark all count.
        Assert.True(DownloadTabTitle.HasChanged(null, "YT-DLP Web | Download"));
        Assert.False(DownloadTabTitle.HasChanged("42% · YT-DLP Web", "42% · YT-DLP Web"));
        Assert.True(DownloadTabTitle.HasChanged("42% · YT-DLP Web", "43% · YT-DLP Web"));
        Assert.True(DownloadTabTitle.HasChanged("✓ Done · YT-DLP Web", "YT-DLP Web | Download"));
    }

    [Fact]
    public void PercentIsClampedAndAveraged() =>
        // 150 clamps to 100 before averaging: (100 + 50) / 2 = 75.
        Assert.Equal("0 of 2 · 75% · YT-DLP Web",
            DownloadTabTitle.Title([
                Job(DownloadJobState.Downloading, 150),
                Job(DownloadJobState.Downloading, 50)
            ]));

}
