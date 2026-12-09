using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadJobRegistryTests
{
    [Fact]
    public void PartitionsAreIsolatedAndSnapshotsAreDetached()
    {
        var registry = new DownloadJobRegistry();
        var one = DownloadJobOwner.ForBrowser("browser-one");
        var two = DownloadJobOwner.ForBrowser("browser-two");
        var request = new DownloadRequest { Url = "https://example.com/a", SponsorBlockCategories = ["sponsor"] };
        var created = Assert.Single(registry.Submit(one, [new(request)]).Jobs);
        request.Url = "mutated";
        request.SponsorBlockCategories.Clear();

        Assert.Equal("https://example.com/a", Assert.Single(registry.List(one)).Url);
        Assert.Empty(registry.List(two));
        Assert.False(registry.UpdateProgress(two, created.Id, new() { IsAcquired = true }));
        Assert.False(registry.Finish(two, created.Id, new() { Success = true }));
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
    public async Task CancelRunsOutsideLockAndRetryReplacesOnlyFailedOrCancelledRows()
    {
        var registry = new DownloadJobRegistry();
        var owner = DownloadJobOwner.ForBrowser("browser");
        var job = Assert.Single(registry.Submit(owner, [Submission("https://example.com/retry")]).Jobs);
        Assert.True(registry.UpdateProgress(owner, job.Id, new() { IsAcquired = true }));
        Assert.False(registry.TryRetry(owner, job.Id, out _));
        Assert.True(registry.Finish(owner, job.Id, new() { ErrorMessage = "failed" }));
        Assert.False(registry.UpdateProgress(owner, job.Id, new() { Percent = 50 }));
        Assert.True(registry.TryRetry(owner, job.Id, out var retry));
        Assert.NotEqual(job.Id, retry!.Id);
        Assert.Equal(job.Url, retry.Url);
        Assert.False(registry.TryRetry(owner, job.Id, out _));

        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Assert.True(registry.SetCancelCallback(owner, retry.Id, () => { entered.Set(); release.Wait(); }));
        var cancel = Task.Run(() => registry.TryCancel(owner, retry.Id));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
        try { Assert.Single(registry.List(owner)); }
        finally { release.Set(); }
        Assert.True(await cancel);
        Assert.False(registry.TryCancel(owner, retry.Id));
    }

    [Fact]
    public void ClearRemovesOnlyTerminalRowsAndTabOwnerDoesNotRetainKeepRunning()
    {
        var registry = new DownloadJobRegistry();
        var tab = DownloadJobOwner.NewTab();
        var rows = registry.Submit(tab, [new(new DownloadRequest { Url = "https://example.com" }, KeepRunning: true)]).Jobs;
        var active = Assert.Single(rows);
        Assert.False(registry.ClearFinished(tab));
        Assert.Single(registry.List(tab));
        Assert.True(registry.Finish(tab, active.Id, new() { Success = true }));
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

    private static DownloadJobSubmission Submission(string url = "https://example.com") => new(new DownloadRequest { Url = url });

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now += span;
    }
}
