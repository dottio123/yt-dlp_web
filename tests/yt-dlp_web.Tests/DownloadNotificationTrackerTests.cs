using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadNotificationTrackerTests
{
    private static DownloadJobSnapshot Job(
        string id,
        DownloadJobState state,
        string? title = null,
        string url = "https://example.com/watch?v=1",
        string? file = null) =>
        new(id, url, title, state, null,
            file is null ? null : new DownloadResult { File = file },
            null, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    [Fact]
    public void SingleJobNotifiesOnceWithTitleAndOutcome()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        Assert.Empty(tracker.Observe([Job("s1", DownloadJobState.Downloading)], isBackground: true).Notifications);

        var done = tracker.Observe([Job("s1", DownloadJobState.Done, title: "A Real Title")], isBackground: true);
        var notification = Assert.Single(done.Notifications);
        Assert.Equal("A Real Title", notification.Title);
        Assert.Equal("Finished", notification.Body);
        Assert.Equal("s1", notification.JobId);
        Assert.Null(notification.BatchId);

        Assert.Empty(tracker.Observe([Job("s1", DownloadJobState.Done, title: "A Real Title")], isBackground: true).Notifications);
    }

    [Fact]
    public void SingleFailedNotificationNeverShowsTheSubmittedUrl()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var observed = tracker.Observe(
            [Job("s1", DownloadJobState.Failed, url: "https://youtube.com/watch?v=secret-token")],
            isBackground: true);

        var notification = Assert.Single(observed.Notifications);
        Assert.Equal("youtube.com", notification.Title);
        Assert.Equal("Failed", notification.Body);
        Assert.DoesNotContain("secret", notification.Title + notification.Body);
    }

    [Fact]
    public void DoneNotificationFallsBackToFileNameOnlyNotPath()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var observed = tracker.Observe(
            [Job("s1", DownloadJobState.Done, file: "/srv/config/downloads/My Video.mp4")],
            isBackground: true);

        Assert.Equal("My Video.mp4", Assert.Single(observed.Notifications).Title);
    }

    [Fact]
    public void TwoBatchesInSequenceEachGetTheirOwnSummary()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);
        Assert.Empty(tracker.Observe(
            [Job("a1", DownloadJobState.Queued), Job("a2", DownloadJobState.Queued)], isBackground: true).Notifications);

        var first = tracker.Observe(
            [Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Done)], isBackground: true);
        Assert.Equal("2 finished", Assert.Single(first.Notifications).Body);

        // Batch B submitted without clearing A: B's summary must not recount A.
        tracker.Register(["b1", "b2"]);
        var second = tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Done),
                Job("b1", DownloadJobState.Done), Job("b2", DownloadJobState.Failed)
            ],
            isBackground: true);
        var notification = Assert.Single(second.Notifications);
        Assert.Equal("1 finished, 1 failed", notification.Body);
        Assert.Null(notification.JobId);
    }

    [Fact]
    public void OverlappingBatchesSummarizeIndependently()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);
        tracker.Register(["b1", "b2"]);

        var first = tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Done),
                Job("b1", DownloadJobState.Downloading), Job("b2", DownloadJobState.Queued)
            ],
            isBackground: true);
        var firstNotification = Assert.Single(first.Notifications);
        Assert.Equal("2 finished", firstNotification.Body);
        Assert.False(string.IsNullOrWhiteSpace(firstNotification.BatchId));

        var second = tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Done),
                Job("b1", DownloadJobState.Done), Job("b2", DownloadJobState.Done)
            ],
            isBackground: true);
        var secondNotification = Assert.Single(second.Notifications);
        Assert.Equal("2 finished", secondNotification.Body);
        // Each batch carries its own id so its notification tag cannot replace the other's.
        Assert.NotEqual(firstNotification.BatchId, secondNotification.BatchId);
    }

    [Fact]
    public void ClearMidBatchStillCountsTheTransitionedJob()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);

        Assert.Empty(tracker.Observe(
            [Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Downloading)], isBackground: true).Notifications);

        // a1 was cleared from the list; its outcome was counted at the transition.
        var observed = tracker.Observe([Job("a2", DownloadJobState.Done)], isBackground: true);
        Assert.Equal("2 finished", Assert.Single(observed.Notifications).Body);
    }

    [Fact]
    public void RetryReplacesTheJobIdInsideABatch()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2", "a3"]);

        Assert.Empty(tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Failed),
                Job("a3", DownloadJobState.Downloading)
            ],
            isBackground: true).Notifications);

        tracker.ReplaceJob("a2", "a2new");
        Assert.Empty(tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2new", DownloadJobState.Downloading),
                Job("a3", DownloadJobState.Done)
            ],
            isBackground: true).Notifications);

        var observed = tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2new", DownloadJobState.Failed),
                Job("a3", DownloadJobState.Done)
            ],
            isBackground: true);
        Assert.Equal("2 finished, 1 failed", Assert.Single(observed.Notifications).Body);
    }

    [Fact]
    public void RetryReplacesASingleJobId()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var failed = tracker.Observe([Job("s1", DownloadJobState.Failed, title: "First Try")], isBackground: true);
        Assert.Equal("Failed", Assert.Single(failed.Notifications).Body);

        tracker.ReplaceJob("s1", "s2");
        var done = tracker.Observe([Job("s2", DownloadJobState.Done, title: "Second Try")], isBackground: true);
        var notification = Assert.Single(done.Notifications);
        Assert.Equal("Second Try", notification.Title);
        Assert.Equal("Finished", notification.Body);
        Assert.Equal("s2", notification.JobId);
    }

    [Fact]
    public void RepeatedSnapshotsDoNotDuplicateBatchNotification()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);
        var snapshot = new[]
        {
            Job("a1", DownloadJobState.Done),
            Job("a2", DownloadJobState.Done)
        };

        Assert.Single(tracker.Observe(snapshot, isBackground: true).Notifications);
        Assert.Empty(tracker.Observe(snapshot, isBackground: true).Notifications);
        Assert.Empty(tracker.Observe(snapshot, isBackground: true).Notifications);
    }

    [Fact]
    public void ForegroundEndLeavesNoEndMark()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        tracker.Observe([Job("s1", DownloadJobState.Downloading)], isBackground: false);
        var observed = tracker.Observe([Job("s1", DownloadJobState.Done)], isBackground: false);

        Assert.Single(observed.Notifications);
        Assert.Null(observed.LastRunFailed);
        Assert.Null(tracker.LastRunFailed);
    }

    [Fact]
    public void BackgroundDoneFreezesDoneMarkUntilCleared()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        tracker.Observe([Job("s1", DownloadJobState.Downloading)], isBackground: true);
        var observed = tracker.Observe([Job("s1", DownloadJobState.Done)], isBackground: true);
        Assert.Equal(false, observed.LastRunFailed);

        tracker.ClearEndMark();
        Assert.Null(tracker.LastRunFailed);
    }

    [Fact]
    public void BackgroundFailureFreezesFailedMark()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        tracker.Observe([Job("s1", DownloadJobState.Downloading)], isBackground: true);
        var observed = tracker.Observe([Job("s1", DownloadJobState.Failed)], isBackground: true);
        Assert.Equal(true, observed.LastRunFailed);
    }

    [Fact]
    public void AllCancelledBatchDoesNotNotify()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);

        var observed = tracker.Observe(
            [Job("a1", DownloadJobState.Cancelled), Job("a2", DownloadJobState.Cancelled)],
            isBackground: true);

        Assert.Empty(observed.Notifications);
        Assert.Null(observed.LastRunFailed);
    }

    [Fact]
    public void UntrackedJobsAreIgnored()
    {
        var tracker = new DownloadNotificationTracker();

        var observed = tracker.Observe([Job("other", DownloadJobState.Done)], isBackground: true);

        Assert.Empty(observed.Notifications);
        Assert.Empty(observed.StartedNotifications);
        Assert.Null(observed.LastRunFailed);
    }

    [Fact]
    public void SingleStartedNotifiesOnceOnFirstObserveEvenInForeground()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        // Started is the Q15 exception to the background-only rule for finish/fail.
        var started = tracker.Observe(
            [Job("s1", DownloadJobState.Downloading, title: "A Real Title")], isBackground: false);
        var notification = Assert.Single(started.StartedNotifications);
        Assert.Equal(DownloadNotificationKind.Started, notification.Kind);
        Assert.Equal("A Real Title", notification.Title);
        Assert.Equal("Download started", notification.Body);
        Assert.Equal("s1", notification.JobId);
        Assert.Null(notification.BatchId);
        // The finish/fail list is untouched by a start.
        Assert.Empty(started.Notifications);

        Assert.Empty(tracker.Observe(
            [Job("s1", DownloadJobState.Downloading, title: "A Real Title")], isBackground: false).StartedNotifications);
    }

    [Fact]
    public void SingleStartedNeverShowsTheSubmittedUrl()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var started = tracker.Observe(
            [Job("s1", DownloadJobState.Queued, url: "https://youtube.com/watch?v=secret-token")],
            isBackground: true);

        var notification = Assert.Single(started.StartedNotifications);
        Assert.Equal("youtube.com", notification.Title);
        Assert.DoesNotContain("secret", notification.Title + notification.Body);
    }

    [Fact]
    public void SingleStartedFallsBackToGenericNameWhenJobAlreadyGone()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var started = tracker.Observe([], isBackground: true);

        var notification = Assert.Single(started.StartedNotifications);
        Assert.Equal("Download", notification.Title);
        Assert.Equal("s1", notification.JobId);
    }

    [Fact]
    public void BatchStartedSummarizesCountAndSharesTheBatchIdWithTheEndSummary()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2", "a3"]);

        var started = tracker.Observe(
            [
                Job("a1", DownloadJobState.Queued), Job("a2", DownloadJobState.Queued),
                Job("a3", DownloadJobState.Downloading)
            ],
            isBackground: false);
        var notification = Assert.Single(started.StartedNotifications);
        Assert.Equal(DownloadNotificationKind.Started, notification.Kind);
        Assert.Equal("Downloads started", notification.Title);
        Assert.Equal("3 downloads started", notification.Body);
        Assert.Null(notification.JobId);
        Assert.False(string.IsNullOrWhiteSpace(notification.BatchId));
        Assert.Empty(started.Notifications);

        var ended = tracker.Observe(
            [
                Job("a1", DownloadJobState.Done), Job("a2", DownloadJobState.Done),
                Job("a3", DownloadJobState.Failed)
            ],
            isBackground: true);
        Assert.Empty(ended.StartedNotifications);
        Assert.Equal(notification.BatchId, Assert.Single(ended.Notifications).BatchId);
    }

    [Fact]
    public void StartedPrecedesFinishWhenFirstSnapshotIsAlreadyTerminal()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var observed = tracker.Observe(
            [Job("s1", DownloadJobState.Failed, title: "Fast Fail")], isBackground: true);

        Assert.Equal("Download started", Assert.Single(observed.StartedNotifications).Body);
        var ended = Assert.Single(observed.Notifications);
        Assert.Equal(DownloadNotificationKind.Ended, ended.Kind);
        Assert.Equal("Failed", ended.Body);
    }

    [Fact]
    public void RetryDoesNotReAnnounceStarted()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);
        Assert.Single(tracker.Observe([Job("s1", DownloadJobState.Downloading)], isBackground: true).StartedNotifications);
        Assert.Single(tracker.Observe([Job("s1", DownloadJobState.Failed, title: "First Try")], isBackground: true).Notifications);

        tracker.ReplaceJob("s1", "s2");
        var retried = tracker.Observe([Job("s2", DownloadJobState.Downloading, title: "Second Try")], isBackground: true);

        Assert.Empty(retried.StartedNotifications);
    }

    [Fact]
    public void PrunedBatchOutcomeCountsWhenLiveRowsAreGone()
    {
        // DRH-255: another tab pruned the finished rows before this tracker saw
        // them; the registry's pruned record carries both outcomes.
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["a1", "a2"]);
        Assert.Empty(tracker.Observe(
            [Job("a1", DownloadJobState.Downloading), Job("a2", DownloadJobState.Queued)], isBackground: true).Notifications);

        var pruned = new[]
        {
            Job("a1", DownloadJobState.Done, title: "One"),
            Job("a2", DownloadJobState.Failed, title: "Two")
        };
        var observed = tracker.Observe([], isBackground: true, pruned);
        Assert.Equal("1 finished, 1 failed", Assert.Single(observed.Notifications).Body);
        Assert.True(observed.LastRunFailed);

        Assert.Empty(tracker.Observe([], isBackground: true, pruned).Notifications);
    }

    [Fact]
    public void PrunedSingleOutcomeNotifiesWithPrunedName()
    {
        var tracker = new DownloadNotificationTracker();
        tracker.Register(["s1"]);

        var pruned = new[] { Job("s1", DownloadJobState.Failed, title: "Pruned Video") };
        var notification = Assert.Single(tracker.Observe([], isBackground: true, pruned).Notifications);
        Assert.Equal("Pruned Video", notification.Title);
        Assert.Equal("Failed", notification.Body);
        Assert.Equal("s1", notification.JobId);

        Assert.Empty(tracker.Observe([], isBackground: true, pruned).Notifications);
    }
}
