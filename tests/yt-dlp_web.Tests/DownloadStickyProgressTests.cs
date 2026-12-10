using yt_dlp_web.Components.Home;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadStickyProgressTests
{
    private static DownloadJobSnapshot Job(
        DownloadJobState state, double? percent = null, string? title = null,
        string url = "https://example.com/watch?v=1") =>
        new(
            Guid.NewGuid().ToString("N"),
            url,
            title,
            state,
            percent is { } value ? new DownloadProgressUpdate { Percent = value } : null,
            null,
            null,
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch);

    [Fact]
    public void HiddenWhileDownloadsCardIsInView()
    {
        var jobs = new[] { Job(DownloadJobState.Downloading, 42, "A Real Title") };

        Assert.False(DownloadStickyProgress.ShouldShow(jobs, downloadsCardNotFullyVisible: false));
        Assert.Null(DownloadStickyProgress.Build(jobs, downloadsCardNotFullyVisible: false));
    }

    [Fact]
    public void HiddenWhenNothingIsActive()
    {
        Assert.Null(DownloadStickyProgress.Build([], downloadsCardNotFullyVisible: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Done, title: "Done One")], downloadsCardNotFullyVisible: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Failed, title: "Failed One")], downloadsCardNotFullyVisible: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Cancelled, title: "Stopped One")], downloadsCardNotFullyVisible: true));
    }

    [Fact]
    public void SingleDownloadingShowsItsTitleAndPercent()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 42.4, "A Real Title")], downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("A Real Title", info.Label);
        Assert.Equal("42%", info.PercentLabel);
        Assert.Equal(42.4, info.Percent);
        Assert.False(info.IsIndeterminate);
        Assert.Equal(1, info.ActiveCount);
    }

    [Fact]
    public void SingleQueuedIsIndeterminateAndSaysQueued()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Queued, title: "Waiting One")], downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("Waiting One", info.Label);
        Assert.Equal("Queued", info.PercentLabel);
        Assert.True(info.IsIndeterminate);
        Assert.Equal(0, info.Percent);
    }

    [Fact]
    public void SingleDownloadingWithoutProgressHasNoPercentLabel()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, title: "Starting One")], downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Null(info.PercentLabel);
        Assert.True(info.IsIndeterminate);
    }

    [Fact]
    public void SeveralActiveShowsRunLabelAndRunPercent()
    {
        // Run-based (DRH-256): (50 + 34 + 0 queued) / 3 = 28, none finished yet.
        var info = DownloadStickyProgress.Build(
            [
                Job(DownloadJobState.Downloading, 50, "One"),
                Job(DownloadJobState.Downloading, 34, "Two"),
                Job(DownloadJobState.Queued, title: "Three")
            ],
            downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("0 of 3 downloading", info.Label);
        Assert.Equal("28%", info.PercentLabel);
        Assert.Equal(28, info.Percent);
        Assert.False(info.IsIndeterminate);
        Assert.Equal(3, info.ActiveCount);
    }

    [Fact]
    public void FinishedJobsCountTowardTheRunSoPercentDoesNotReset()
    {
        // (100 finished + 50) / 2 = 75: the bar keeps the finished job's share.
        var info = DownloadStickyProgress.Build(
            [
                Job(DownloadJobState.Done, title: "One"),
                Job(DownloadJobState.Downloading, 50, "Two")
            ],
            downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("1 of 2 downloading", info.Label);
        Assert.Equal("75%", info.PercentLabel);
        Assert.Equal(75, info.Percent);
        Assert.Equal(1, info.ActiveCount);
    }

    [Fact]
    public void CallerSuppliedRunProgressWinsOverTheSnapshot()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 50, "Two")],
            downloadsCardNotFullyVisible: true,
            runProgress: new DownloadRunProgressInfo(3, 2, (200d + 50d) / 3d));

        Assert.NotNull(info);
        Assert.Equal("2 of 3 downloading", info.Label);
        Assert.Equal("83%", info.PercentLabel);
        Assert.Equal(250d / 3d, info.Percent);
    }

    [Fact]
    public void PercentIsClampedAbove100()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 150, "Over One")], downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("100%", info.PercentLabel);
        Assert.Equal(100, info.Percent);
    }

    [Fact]
    public void SingleWithoutTitleFallsBackToTheSubmittedUrlLikeTheList()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 10)], downloadsCardNotFullyVisible: true);

        Assert.NotNull(info);
        Assert.Equal("https://example.com/watch?v=1", info.Label);
    }
}
