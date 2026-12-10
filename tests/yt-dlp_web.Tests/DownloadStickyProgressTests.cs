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

        Assert.False(DownloadStickyProgress.ShouldShow(jobs, downloadsCardOutOfView: false));
        Assert.Null(DownloadStickyProgress.Build(jobs, downloadsCardOutOfView: false));
    }

    [Fact]
    public void HiddenWhenNothingIsActive()
    {
        Assert.Null(DownloadStickyProgress.Build([], downloadsCardOutOfView: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Done, title: "Done One")], downloadsCardOutOfView: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Failed, title: "Failed One")], downloadsCardOutOfView: true));
        Assert.Null(DownloadStickyProgress.Build(
            [Job(DownloadJobState.Cancelled, title: "Stopped One")], downloadsCardOutOfView: true));
    }

    [Fact]
    public void SingleDownloadingShowsItsTitleAndPercent()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 42.4, "A Real Title")], downloadsCardOutOfView: true);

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
            [Job(DownloadJobState.Queued, title: "Waiting One")], downloadsCardOutOfView: true);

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
            [Job(DownloadJobState.Downloading, title: "Starting One")], downloadsCardOutOfView: true);

        Assert.NotNull(info);
        Assert.Null(info.PercentLabel);
        Assert.True(info.IsIndeterminate);
    }

    [Fact]
    public void SeveralActiveShowsCountLabelAndAveragesReportingJobsOnly()
    {
        // (50 + 34) / 2 = 42; the queued job counts toward "3 downloading" only.
        var info = DownloadStickyProgress.Build(
            [
                Job(DownloadJobState.Downloading, 50, "One"),
                Job(DownloadJobState.Downloading, 34, "Two"),
                Job(DownloadJobState.Queued, title: "Three")
            ],
            downloadsCardOutOfView: true);

        Assert.NotNull(info);
        Assert.Equal("3 downloading", info.Label);
        Assert.Equal("42%", info.PercentLabel);
        Assert.Equal(42, info.Percent);
        Assert.False(info.IsIndeterminate);
        Assert.Equal(3, info.ActiveCount);
    }

    [Fact]
    public void PercentIsClampedAbove100()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 150, "Over One")], downloadsCardOutOfView: true);

        Assert.NotNull(info);
        Assert.Equal("100%", info.PercentLabel);
        Assert.Equal(100, info.Percent);
    }

    [Fact]
    public void SingleWithoutTitleFallsBackToTheSubmittedUrlLikeTheList()
    {
        var info = DownloadStickyProgress.Build(
            [Job(DownloadJobState.Downloading, 10)], downloadsCardOutOfView: true);

        Assert.NotNull(info);
        Assert.Equal("https://example.com/watch?v=1", info.Label);
    }
}
