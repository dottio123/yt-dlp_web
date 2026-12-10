using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadRunProgressTrackerTests
{
    private static readonly DateTimeOffset T0 = DateTimeOffset.UnixEpoch;

    private static DownloadJobSnapshot Job(
        string id, DownloadJobState state, double? percent = null, double createdOffsetSeconds = 0) =>
        new(
            id,
            "https://example.com/watch?v=1",
            null,
            state,
            percent is { } value ? new DownloadProgressUpdate { Percent = value } : null,
            null,
            null,
            T0.AddSeconds(createdOffsetSeconds),
            T0);

    [Fact]
    public void BatchPercentKeepsRisingAcrossJobsInsteadOfResetting()
    {
        var tracker = new DownloadRunProgressTracker();

        // Batch of 2 starts: (0 + 0) / 2.
        Assert.Equal(new DownloadRunProgressInfo(2, 0, 0),
            tracker.Observe([Job("a", DownloadJobState.Queued), Job("b", DownloadJobState.Queued, createdOffsetSeconds: 1)]));

        // First job at 80%: 40 overall.
        Assert.Equal(new DownloadRunProgressInfo(2, 0, 40),
            tracker.Observe([Job("a", DownloadJobState.Downloading, 80), Job("b", DownloadJobState.Queued, createdOffsetSeconds: 1)]));

        // First finishes, second starts at 10%: (100 + 10) / 2 = 55 — no reset to 10.
        Assert.Equal(new DownloadRunProgressInfo(2, 1, 55),
            tracker.Observe([Job("a", DownloadJobState.Done), Job("b", DownloadJobState.Downloading, 10, createdOffsetSeconds: 1)]));

        // Idle snapshot ends the run.
        Assert.Null(tracker.Observe([Job("a", DownloadJobState.Done), Job("b", DownloadJobState.Done, createdOffsetSeconds: 1)]));
        Assert.Null(tracker.Current);
    }

    [Fact]
    public void NewRunExcludesStaleTerminalRowsFromEarlierRuns()
    {
        var tracker = new DownloadRunProgressTracker();
        tracker.Observe([Job("old", DownloadJobState.Done, createdOffsetSeconds: -100)]);
        tracker.Observe([Job("old", DownloadJobState.Done, createdOffsetSeconds: -100)]);

        // A later single download starts a fresh run; the old Done row is not part of it.
        var info = tracker.Observe([
            Job("old", DownloadJobState.Done, createdOffsetSeconds: -100),
            Job("new", DownloadJobState.Downloading, 30)
        ]);

        Assert.Equal(new DownloadRunProgressInfo(1, 0, 30), info);
    }

    [Fact]
    public void JobAddedWhileRunIsActiveJoinsTheRun()
    {
        var tracker = new DownloadRunProgressTracker();
        tracker.Observe([Job("a", DownloadJobState.Downloading, 50)]);

        // Single submitted during the run: (50 + 0) / 2 = 25.
        var info = tracker.Observe([
            Job("a", DownloadJobState.Downloading, 50),
            Job("b", DownloadJobState.Queued, createdOffsetSeconds: 10)
        ]);

        Assert.Equal(new DownloadRunProgressInfo(2, 0, 25), info);
    }

    [Fact]
    public void FinishedJobClearedMidRunStillCounts()
    {
        var tracker = new DownloadRunProgressTracker();
        tracker.Observe([Job("a", DownloadJobState.Downloading, 100), Job("b", DownloadJobState.Queued, createdOffsetSeconds: 1)]);
        tracker.Observe([Job("a", DownloadJobState.Done), Job("b", DownloadJobState.Downloading, 20, createdOffsetSeconds: 1)]);

        // "a" was cleared from the list; its 100 still counts: (100 + 20) / 2 = 60.
        var info = tracker.Observe([Job("b", DownloadJobState.Downloading, 20, createdOffsetSeconds: 1)]);

        Assert.Equal(new DownloadRunProgressInfo(2, 1, 60), info);
    }

    [Fact]
    public void ReplaceJobSwapsTheSlotWithoutDoubleCounting()
    {
        var tracker = new DownloadRunProgressTracker();
        tracker.Observe([Job("a", DownloadJobState.Downloading, 50), Job("b", DownloadJobState.Queued, createdOffsetSeconds: 1)]);
        tracker.Observe([Job("a", DownloadJobState.Failed), Job("b", DownloadJobState.Downloading, 50, createdOffsetSeconds: 1)]);

        tracker.ReplaceJob("a", "a-retry");
        var info = tracker.Observe([
            Job("a-retry", DownloadJobState.Queued, createdOffsetSeconds: 20),
            Job("b", DownloadJobState.Downloading, 50, createdOffsetSeconds: 1)
        ]);

        // Failed slot replaced by the queued retry: (0 + 50) / 2 = 25, still 2 jobs.
        Assert.Equal(new DownloadRunProgressInfo(2, 0, 25), info);
    }

    [Fact]
    public void ForJobsTreatsEveryListedJobAsTheRun()
    {
        var info = DownloadRunProgressInfo.ForJobs([
            Job("a", DownloadJobState.Done),
            Job("b", DownloadJobState.Downloading, 150),
            Job("c", DownloadJobState.Queued, createdOffsetSeconds: 1)
        ]);

        // (100 + clamped 100 + 0) / 3.
        Assert.Equal(3, info.Total);
        Assert.Equal(1, info.Finished);
        Assert.Equal(200d / 3d, info.Percent);
        Assert.Equal(new DownloadRunProgressInfo(0, 0, 0), DownloadRunProgressInfo.ForJobs([]));
    }
}
