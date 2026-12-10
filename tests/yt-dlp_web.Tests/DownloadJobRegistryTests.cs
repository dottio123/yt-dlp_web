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
    public void EnforcesBatchAndBrowserCapsIncludingTerminalRows()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        Assert.False(registry.Submit(owner, Enumerable.Range(0, 26).Select(_ => Submission()).ToArray()).Accepted);
        Assert.Equal(25, registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs.Count);
        Assert.False(registry.Submit(owner, Enumerable.Range(0, 26).Select(_ => Submission()).ToArray()).Accepted);
        foreach (var job in registry.List(owner)) Assert.True(registry.Finish(owner, job.Id, new() { Success = false, ErrorMessage = "failed" }));
        Assert.Equal(25, registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs.Count);
        Assert.False(registry.Submit(owner, [Submission()]).Accepted);
        Assert.Contains("Clear finished", registry.Submit(owner, [Submission()]).Error);
        Assert.True(registry.ClearFinished(owner));
        Assert.Equal(25, registry.Submit(owner, Enumerable.Range(0, 25).Select(_ => Submission()).ToArray()).Jobs.Count);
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
    public void ProgressTitleIsStoredAndTitleOnlyUpdatesKeepProgress()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var job = Assert.Single(registry.Submit(owner, [Submission("https://example.com/title")]).Jobs);

        Assert.True(registry.UpdateProgress(owner, job.Id, new() { Percent = 42, IsAcquired = true }));
        Assert.True(registry.UpdateProgress(owner, job.Id, new() { Title = "Video Title", TitleOnly = true }));

        var row = Assert.Single(registry.List(owner));
        Assert.Equal("Video Title", row.Title);
        Assert.Equal(42, row.Progress!.Percent);
        Assert.True(registry.Finish(owner, job.Id, new() { ErrorMessage = "failed" }));
        Assert.Equal("Video Title", Assert.Single(registry.List(owner)).Title);
        Assert.True(registry.TryRetry(owner, job.Id, out var retry));
        Assert.Equal("Video Title", retry!.Title);
    }

    private static DownloadJobSubmission Submission(string url = "https://example.com") => new(new DownloadRequest { Url = url });

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now += span;
    }
}
