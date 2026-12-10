using yt_dlp_web.Components.Home;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class NotificationJobClickTests
{
    private static DownloadJobSnapshot Job(string id, DownloadJobState state) => new(
        id, "https://example.com/watch?v=1", null, state, null, null, null,
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    [Fact]
    public void LiveDoneOpensResultAndLiveFailedShowsFailure()
    {
        var done = Job("done", DownloadJobState.Done);
        var (doneAction, doneJob) = NotificationJobClick.Resolve(done, null, null);
        Assert.Equal(NotificationJobClickAction.OpenResult, doneAction);
        Assert.Same(done, doneJob);

        var failed = Job("failed", DownloadJobState.Failed);
        var (failedAction, failedJob) = NotificationJobClick.Resolve(failed, null, null);
        Assert.Equal(NotificationJobClickAction.ShowFailure, failedAction);
        Assert.Same(failed, failedJob);
    }

    [Fact]
    public void StillListedCancelledOrRunningScrollsToTheListShowingIt()
    {
        var cancelled = Job("cancelled", DownloadJobState.Cancelled);
        var (cancelledAction, cancelledJob) = NotificationJobClick.Resolve(cancelled, null, null);
        Assert.Equal(NotificationJobClickAction.ScrollToJobs, cancelledAction);
        Assert.Same(cancelled, cancelledJob);

        var downloading = Job("downloading", DownloadJobState.Downloading);
        Assert.Equal(NotificationJobClickAction.ScrollToJobs,
            NotificationJobClick.Resolve(downloading, null, null).Action);
    }

    [Fact]
    public void PrunedFailureReshowsFailureFromRememberedSnapshot()
    {
        var remembered = Job("gone-failed", DownloadJobState.Failed);
        var (action, job) = NotificationJobClick.Resolve(null, DownloadJobState.Failed, remembered);

        Assert.Equal(NotificationJobClickAction.ShowFailure, action);
        Assert.Same(remembered, job);
    }

    [Fact]
    public void PrunedSuccessGoesToHistoryAndPrunedCancelledScrollsToList()
    {
        var (doneAction, doneJob) = NotificationJobClick.Resolve(null, DownloadJobState.Done, null);
        Assert.Equal(NotificationJobClickAction.GoToHistory, doneAction);
        Assert.Null(doneJob);

        Assert.Equal(NotificationJobClickAction.ScrollToJobs,
            NotificationJobClick.Resolve(null, DownloadJobState.Cancelled, null).Action);
    }

    [Fact]
    public void UnknownJobDoesNothing()
    {
        var (action, job) = NotificationJobClick.Resolve(null, null, null);

        Assert.Equal(NotificationJobClickAction.None, action);
        Assert.Null(job);
    }
}
