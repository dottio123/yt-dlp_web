using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadJobRegistryTests
{
    [Fact]
    public async Task PartitionsAreIsolatedAndSnapshotsAreDetached()
    {
        var registry = new DownloadJobRegistry();
        var one = DownloadJobOwner.ForBrowser("browser-one");
        var two = DownloadJobOwner.ForBrowser("browser-two");
        var request = new DownloadRequest { Url = "https://example.com/a", SponsorBlockCategories = ["sponsor"] };
        var created = Assert.Single(registry.Submit(one, [new(request)], null, out var attempts).Jobs);
        await using var attempt = Assert.Single(attempts);
        request.Url = "mutated";
        request.SponsorBlockCategories.Clear();

        Assert.Equal("https://example.com/a", Assert.Single(registry.List(one)).Url);
        Assert.Empty(registry.List(two));
        Assert.False(registry.TryCancel(two, created.Id));
        Assert.False(registry.TryRetry(two, created.Id, out _));
        Assert.False(registry.ClearFinished(two));
        Assert.False(registry.UpdateProgress(two, created.Id, new() { IsAcquired = true }));
        Assert.False(registry.Finish(two, created.Id, new() { Success = true }));
        Assert.True(registry.CanStart(attempt));
        Assert.True(registry.TryCancel(one, created.Id));
        Assert.True(attempt.Cancellation.IsCancellationRequested);
        Assert.False(registry.CanStart(attempt));
        Assert.True(registry.Finish(one, created.Id, new() { ErrorMessage = "failed" }));
        Assert.False(registry.TryRetry(two, created.Id, out _));
        Assert.False(registry.ClearFinished(two));
        Assert.Equal(DownloadJobState.Cancelled, Assert.Single(registry.List(one)).State);
    }

    [Fact]
    public void EnforcesBatchCapAndPrunesFinishedRowsInsteadOfBlockingAtRowCap()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        Assert.False(registry.Submit(owner, Enumerable.Range(0, 26).Select(_ => Submission()).ToArray()).Accepted);
        var first = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(25, first.Count);
        Assert.False(registry.Submit(owner, Enumerable.Range(0, 26).Select(_ => Submission()).ToArray()).Accepted);
        foreach (var job in registry.List(owner)) Assert.True(registry.Finish(owner, job.Id, new() { Success = false, ErrorMessage = "failed" }));
        var second = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(25, second.Count);
        Assert.Equal(50, registry.List(owner).Count);

        // Row 51 fits by dropping exactly one oldest finished row; queued rows stay.
        // (Finished rows are prunable only once the tracker observation is acked.)
        registry.MarkTerminalObserved(owner, first.Select(job => job.Id).ToArray());
        var extra = registry.Submit(owner, [Submission()]);
        Assert.True(extra.Accepted);
        var visible = registry.List(owner);
        Assert.Equal(50, visible.Count);
        Assert.Contains(extra.Jobs[0].Id, visible.Select(job => job.Id));
        Assert.All(second, job => Assert.Contains(visible, row => row.Id == job.Id));
        Assert.Equal(24, first.Count(job => visible.Any(row => row.Id == job.Id)));

        Assert.True(registry.ClearFinished(owner));
        Assert.Equal(26, registry.List(owner).Count);
        Assert.Equal(24, registry.Submit(owner, Enumerable.Range(0, 24).Select(_ => Submission()).ToArray()).Jobs.Count);
        Assert.Equal(50, registry.List(owner).Count);
    }

    [Fact]
    public void SubmitPrunesOnlyOldestFinishedRowsAndRejectsAtomicallyWhenActiveRowsFillQueue()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var registry = new DownloadJobRegistry(clock);
        var owner = DownloadJobOwner.ForBrowser("browser");

        var first = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        foreach (var job in first)
            Assert.True(registry.Finish(owner, job.Id, new() { Success = true }));
        clock.Advance(TimeSpan.FromMinutes(1));
        var second = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(50, registry.List(owner).Count);

        // 25 more: exactly the 25 finished first-batch rows are dropped, none of the queued second batch.
        registry.MarkTerminalObserved(owner, first.Select(job => job.Id).ToArray());
        clock.Advance(TimeSpan.FromMinutes(1));
        var third = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(25, third.Count);
        var visible = registry.List(owner);
        Assert.Equal(50, visible.Count);
        Assert.All(first, job => Assert.DoesNotContain(visible, row => row.Id == job.Id));
        Assert.All(second.Concat(third), job => Assert.Contains(visible, row => row.Id == job.Id && row.State == DownloadJobState.Queued));

        // Finish one queued row, then ask for 25: one droppable row cannot make room, so the
        // submit rejects and the finished row is left in place (no partial prune).
        var finished = second[0];
        Assert.True(registry.Finish(owner, finished.Id, new() { Success = false, ErrorMessage = "failed" }));
        var rejected = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray());
        Assert.False(rejected.Accepted);
        Assert.Contains("Queue is full", rejected.Error);
        Assert.Equal(50, registry.List(owner).Count);
        Assert.Contains(registry.List(owner), row => row.Id == finished.Id);

        // A single submit prunes that one finished row instead of blocking, once acked.
        registry.MarkTerminalObserved(owner, [finished.Id]);
        var single = registry.Submit(owner, [Submission()]);
        Assert.True(single.Accepted);
        visible = registry.List(owner);
        Assert.Equal(50, visible.Count);
        Assert.DoesNotContain(visible, row => row.Id == finished.Id);
        Assert.Contains(visible, row => row.Id == single.Jobs[0].Id);
        Assert.All(second.Skip(1), job => Assert.Contains(visible, row => row.Id == job.Id));
    }

    [Fact]
    public void SubmitPrunesFinishedRowsOldestFirst()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var registry = new DownloadJobRegistry(clock);
        var owner = DownloadJobOwner.ForBrowser("browser");

        var first = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        // Finish the first five, one second apart, so UpdatedAt order matches submission order.
        foreach (var job in first.Take(5))
        {
            Assert.True(registry.Finish(owner, job.Id, new() { Success = true }));
            clock.Advance(TimeSpan.FromSeconds(1));
        }
        var second = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(50, registry.List(owner).Count);

        // Three past the cap drop the three oldest finished rows only.
        registry.MarkTerminalObserved(owner, first.Take(5).Select(job => job.Id).ToArray());
        var extra = registry.Submit(owner, Enumerable.Range(0, 3).Select(_ => Submission()).ToArray());
        Assert.True(extra.Accepted);
        var visible = registry.List(owner);
        Assert.Equal(50, visible.Count);
        Assert.All(first.Take(3), job => Assert.DoesNotContain(visible, row => row.Id == job.Id));
        Assert.All(first.Skip(3), job => Assert.Contains(visible, row => row.Id == job.Id));
        Assert.All(second, job => Assert.Contains(visible, row => row.Id == job.Id));
        Assert.All(extra.Jobs, job => Assert.Contains(visible, row => row.Id == job.Id));
    }

    [Fact]
    public void PruningWaitsUntilTrackerObservesTerminalBatchOutcomes()
    {
        // DRH-246 review probe: a 2-job batch (1 success + 1 failure) finishing
        // between tracker snapshots must not lose the failure from the batch
        // summary or the tab end mark when a submit prunes rows past the cap.
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var tracker = new DownloadNotificationTracker();

        var batch = registry.Submit(owner, [Submission(), Submission()]).Jobs;
        tracker.Register(batch.Select(job => job.Id).ToArray());
        // Fill the queue to the 50-row cap with untracked queued rows.
        _ = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        _ = registry.Submit(owner, Enumerable.Range(0, 23).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(50, registry.List(owner).Count);
        Assert.Empty(tracker.Observe(registry.List(owner), isBackground: true).Notifications);

        var succeeded = batch[0];
        var failed = batch[1];
        Assert.True(registry.Finish(owner, succeeded.Id, new() { Success = true }));
        Assert.True(registry.Finish(owner, failed.Id, new() { Success = false, ErrorMessage = "failed" }));

        // Before the tracker observes those outcomes, pruning must not drop them:
        // the submit that would prune rejects and both rows stay.
        Assert.False(registry.Submit(owner, [Submission()]).Accepted);
        Assert.Contains(registry.List(owner), row => row.Id == succeeded.Id);
        Assert.Contains(registry.List(owner), row => row.Id == failed.Id);

        // Tracker consumes the terminal snapshot: summary counts both, mark is failure.
        var observed = tracker.Observe(registry.List(owner), isBackground: true);
        Assert.Equal("1 finished, 1 failed", Assert.Single(observed.Notifications).Body);
        Assert.True(observed.LastRunFailed);

        // Home acks after that render; now submits prune the success (finished
        // first), then the failure, and neither is ever re-notified.
        registry.MarkTerminalObserved(owner, [succeeded.Id, failed.Id]);
        Assert.True(registry.Submit(owner, [Submission()]).Accepted);
        Assert.DoesNotContain(registry.List(owner), row => row.Id == succeeded.Id);
        Assert.Contains(registry.List(owner), row => row.Id == failed.Id);
        Assert.True(registry.Submit(owner, [Submission()]).Accepted);
        Assert.DoesNotContain(registry.List(owner), row => row.Id == failed.Id);
        Assert.Empty(tracker.Observe(registry.List(owner), isBackground: true).Notifications);
    }

    [Fact]
    public async Task RetryBindsCancelBeforeDispatchAndSignalsOutsideTheRegistryLock()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var job = Assert.Single(registry.Submit(owner, [Submission("https://example.com/retry")]).Jobs);
        Assert.True(registry.UpdateProgress(owner, job.Id, new() { IsAcquired = true }));
        Assert.False(registry.TryRetry(owner, job.Id, out _));
        Assert.True(registry.Finish(owner, job.Id, new() { ErrorMessage = "failed" }));
        Assert.False(registry.UpdateProgress(owner, job.Id, new() { Percent = 50 }));
        Assert.True(registry.TryRetry(owner, job.Id, out var retry, out var attempt));
        Assert.NotNull(attempt);
        Assert.NotEqual(job.Id, retry!.Id);
        Assert.Equal(job.Url, retry.Url);
        Assert.False(registry.TryRetry(owner, job.Id, out _));

        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var registration = attempt.Cancellation.Register(() =>
        {
            entered.Set();
            release.Wait(TimeSpan.FromSeconds(10));
        });
        var cancel = Task.Run(() => registry.TryCancel(owner, retry.Id));
        Task? cleanup = null;
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
            Assert.False(registry.CanStart(attempt));
            Assert.True(registry.Finish(owner, retry.Id, new() { ErrorMessage = "failed before token observation" }));
            Assert.Equal(DownloadJobState.Cancelled, Assert.Single(registry.List(owner)).State);
            Assert.False(registry.TryCancel(owner, retry.Id));
            cleanup = attempt.DisposeAsync().AsTask();
            Assert.False(cleanup.IsCompleted);
        }
        finally
        {
            release.Set();
            Assert.True(await cancel.WaitAsync(TimeSpan.FromSeconds(5)));
            await (cleanup ?? attempt.DisposeAsync().AsTask());
        }
    }

    [Fact]
    public async Task RetryWithSavedCookiesKeepsTheRecordedKeepRunningChoice()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var job = Assert.Single(registry.Submit(owner,
            [new(new DownloadRequest { Url = "https://example.com/keep" }, KeepRunning: true)], null).Jobs);
        Assert.True(registry.Finish(owner, job.Id, new() { ErrorMessage = "failed" }));

        Assert.True(registry.TryRetry(owner, job.Id, out var replacement, out var attempt, useSavedCookies: true));
        await using var retry = Assert.IsType<DownloadJobAttempt>(attempt);
        Assert.NotNull(replacement);
        Assert.True(retry.KeepRunning);
        Assert.True(retry.UseSavedCookies);
    }

    [Fact]
    public async Task ClearRemovesOnlyTerminalRowsAndTabOwnerDoesNotRetainKeepRunning()
    {
        var registry = new DownloadJobRegistry();
        var tab = DownloadJobOwner.NewTab();
        var active = Assert.Single(registry.Submit(tab,
            [new(new DownloadRequest { Url = "https://example.com" }, KeepRunning: true)], null, out var attempts).Jobs);
        await using var attempt = Assert.Single(attempts);
        Assert.False(attempt.KeepRunning);
        var reloaded = DownloadJobOwner.NewTab();
        Assert.Empty(registry.List(reloaded));
        Assert.False(registry.TryCancel(reloaded, active.Id));
        Assert.False(registry.ClearFinished(tab));
        Assert.Single(registry.List(tab));
        Assert.True(registry.TryCancel(tab, active.Id));
        Assert.True(attempt.Cancellation.IsCancellationRequested);
        Assert.True(registry.Finish(tab, active.Id, new() { ErrorMessage = "cancelled" }));
        Assert.True(registry.ClearFinished(tab));
        Assert.Empty(registry.List(tab));
    }

    [Fact]
    public void IdleEvictionUsesMeaningfulActivityAndKeepsActiveWork()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var registry = new DownloadJobRegistry(clock);
        var idle = DownloadJobOwner.ForBrowser("idle");
        var active = DownloadJobOwner.ForBrowser("active");
        var old = Assert.Single(registry.Submit(idle, [Submission()]).Jobs);
        var running = Assert.Single(registry.Submit(active, [Submission()]).Jobs);
        registry.Finish(idle, old.Id, new() { Success = true });
        registry.UpdateProgress(active, running.Id, new() { IsAcquired = true });
        clock.Advance(TimeSpan.FromHours(24));
        Assert.Equal(1, registry.SweepIdle());
        Assert.Empty(registry.List(idle));
        Assert.Single(registry.List(active));
        registry.Finish(active, running.Id, new() { Success = true });
        clock.Advance(TimeSpan.FromHours(23));
        registry.RecordPageOpened(active);
        clock.Advance(TimeSpan.FromHours(23));
        Assert.Equal(0, registry.SweepIdle());
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(1, registry.SweepIdle());
    }

    [Fact]
    public void OpeningUnusedPageDoesNotCreatePartition()
    {
        var clock = new TestClock(DateTimeOffset.UnixEpoch);
        var registry = new DownloadJobRegistry(clock);
        registry.RecordPageOpened(DownloadJobOwner.NewTab());
        clock.Advance(TimeSpan.FromHours(24));
        Assert.Equal(0, registry.SweepIdle());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SubmitRetryClearAndSweepRaceAtCapacity(bool allTerminal)
    {
        var clock = new TestClock(DateTimeOffset.UnixEpoch);
        var registry = new DownloadJobRegistry(clock);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var batch = Enumerable.Range(0, 25).Select(_ => Submission()).ToArray();
        var rows = registry.Submit(owner, batch).Jobs.Concat(registry.Submit(owner, batch).Jobs).ToArray();
        var originalLive = allTerminal ? Array.Empty<string>() : rows.Skip(25).Select(row => row.Id).ToArray();
        foreach (var row in allTerminal ? rows : rows.Take(25))
            Assert.True(registry.Finish(owner, row.Id, new() { ErrorMessage = "failed" }));
        clock.Advance(TimeSpan.FromHours(24));

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<T> AtGate<T>(Func<T> action)
        {
            await gate.Task;
            return action();
        }

        var submit = AtGate(() => registry.Submit(owner, batch));
        var retry = AtGate(() => registry.TryRetry(owner, rows[0].Id, out var row) ? row : null);
        var duplicateRetry = AtGate(() => registry.TryRetry(owner, rows[0].Id, out var row) ? row : null);
        var clear = AtGate(() => registry.ClearFinished(owner));
        var sweep = AtGate(registry.SweepIdle);
        gate.SetResult();
        await Task.WhenAll(submit, retry, duplicateRetry, clear, sweep);

        var visible = registry.List(owner);
        Assert.InRange(visible.Count, 0, 50);
        Assert.All(originalLive, id => Assert.Contains(visible, row => row.Id == id && row.State == DownloadJobState.Queued));
        Assert.All((await submit).Jobs, row => Assert.Contains(visible, item => item.Id == row.Id));
        var retried = await retry;
        var alsoRetried = await duplicateRetry;
        Assert.True(retried == null || alsoRetried == null);
        if ((retried ?? alsoRetried) is { } replacement)
            Assert.Contains(visible, row => row.Id == replacement.Id);
    }

    [Fact]
    public void ProgressTitleIsStoredWithProgressAndCarriedAcrossRetry()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var job = Assert.Single(registry.Submit(owner, [Submission("https://example.com/title")]).Jobs);

        Assert.True(registry.UpdateProgress(owner, job.Id, new() { Percent = 42, IsAcquired = true }));
        Assert.True(registry.UpdateProgress(owner, job.Id, new() { Title = "Video Title", Percent = 43 }));

        var row = Assert.Single(registry.List(owner));
        Assert.Equal("Video Title", row.Title);
        Assert.Equal(43, row.Progress!.Percent);
        Assert.True(registry.Finish(owner, job.Id, new() { ErrorMessage = "failed" }));
        Assert.Equal("Video Title", Assert.Single(registry.List(owner)).Title);
        Assert.True(registry.TryRetry(owner, job.Id, out var retry));
        Assert.Equal("Video Title", retry!.Title);
    }

    [Fact]
    public void PruneByOneTabStillLetsOtherTabTrackerCountItsBatch()
    {
        // DRH-255 two-tab probe: tab B's batch finishes unseen by tab B's tracker,
        // tab A acks (same browser partition) and submits past the cap, pruning
        // tab B's rows. The pruned record must let tab B count both outcomes.
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var registry = new DownloadJobRegistry(clock);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var tabBTracker = new DownloadNotificationTracker();

        var batch = registry.Submit(owner, [Submission(), Submission()]).Jobs;
        tabBTracker.Register(batch.Select(job => job.Id).ToArray());
        Assert.Empty(tabBTracker.Observe(registry.List(owner), isBackground: true).Notifications);
        _ = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
        _ = registry.Submit(owner, Enumerable.Range(0, 23).Select(_ => Submission()).ToArray()).Jobs;
        Assert.Equal(50, registry.List(owner).Count);

        Assert.True(registry.Finish(owner, batch[0].Id, new() { Success = true }));
        Assert.True(registry.Finish(owner, batch[1].Id, new() { Success = false, ErrorMessage = "failed" }));

        // Tab A renders the finished rows (its tracker counts nothing untracked)
        // and acks; that ack makes the rows prunable for tab A's submits.
        registry.MarkTerminalObserved(owner, batch.Select(job => job.Id).ToArray());
        Assert.True(registry.Submit(owner, [Submission(), Submission()]).Accepted);
        Assert.DoesNotContain(registry.List(owner), row => batch.Any(job => job.Id == row.Id));

        var pruned = registry.ListPrunedTerminal(owner);
        Assert.Equal(2, pruned.Count);
        Assert.Contains(pruned, row => row.Id == batch[0].Id && row.State == DownloadJobState.Done);
        Assert.Contains(pruned, row => row.Id == batch[1].Id && row.State == DownloadJobState.Failed);

        // Tab B thaws: counting from the pruned record gives the full summary
        // and the failure end mark, and never re-notifies.
        var observed = tabBTracker.Observe(registry.List(owner), isBackground: true, pruned);
        Assert.Equal("1 finished, 1 failed", Assert.Single(observed.Notifications).Body);
        Assert.True(observed.LastRunFailed);
        Assert.Empty(tabBTracker.Observe(registry.List(owner), isBackground: true, pruned).Notifications);

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Empty(registry.ListPrunedTerminal(owner));
    }

    [Fact]
    public void SubmitAtCapWithNothingActiveReportsFinishedUpdatingNotCancelAdvice()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var rows = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs
            .Concat(registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs);
        foreach (var job in rows)
            Assert.True(registry.Finish(owner, job.Id, new() { Success = true }));

        // All 50 rows are finished but unacknowledged: nothing to cancel.
        var rejected = registry.Submit(owner, [Submission()]);
        Assert.False(rejected.Accepted);
        Assert.Equal("Finished downloads are still updating; try again.", rejected.Error);

        // With a queued row present the cancel advice fits again.
        var activeOwner = DownloadJobOwner.ForBrowser("active-owner");
        var activeRows = registry.Submit(activeOwner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs
            .Concat(registry.Submit(activeOwner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs)
            .ToArray();
        foreach (var job in activeRows.Skip(1))
            Assert.True(registry.Finish(activeOwner, job.Id, new() { Success = true }));
        var activeRejected = registry.Submit(activeOwner, [Submission()]);
        Assert.False(activeRejected.Accepted);
        Assert.Contains("Queue is full", activeRejected.Error);
        Assert.Contains("Cancel a queued or running download", activeRejected.Error);
    }

    [Fact]
    public void ClearFinishedKeepsOutcomeBrieflyThenExpiresAndRecordIsBounded()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var registry = new DownloadJobRegistry(clock);
        var owner = DownloadJobOwner.ForBrowser("browser");

        var job = Assert.Single(registry.Submit(owner, [Submission()]).Jobs);
        Assert.True(registry.Finish(owner, job.Id, new() { Success = true }));
        Assert.True(registry.ClearFinished(owner));
        Assert.Empty(registry.List(owner));
        var kept = Assert.Single(registry.ListPrunedTerminal(owner));
        Assert.Equal(job.Id, kept.Id);
        Assert.Equal(DownloadJobState.Done, kept.State);

        clock.Advance(TimeSpan.FromMinutes(2) - TimeSpan.FromSeconds(1));
        Assert.Single(registry.ListPrunedTerminal(owner));
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Empty(registry.ListPrunedTerminal(owner));

        // 225 cleared outcomes inside the window: only the newest 200 are kept.
        for (var batch = 0; batch < 9; batch++)
        {
            var rows = registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs;
            foreach (var row in rows)
                Assert.True(registry.Finish(owner, row.Id, new() { Success = true }));
            Assert.True(registry.ClearFinished(owner));
        }
        Assert.Equal(200, registry.ListPrunedTerminal(owner).Count);
    }

    private static DownloadJobSubmission Submission(string url = "https://example.com") => new(new DownloadRequest { Url = url });

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now += span;
    }
}
