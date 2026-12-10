using yt_dlp_web.Components.Home;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class TerminalClickHistoryTests
{
    private static DownloadJobSnapshot Job(
        string id, DownloadJobState state, string? diagnostic = null) => new(
        id, "https://example.com/watch?v=1", null, state, null, null, diagnostic,
        DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);

    [Fact]
    public void KeepsFailureSnapshotButOnlyStateForDone()
    {
        var history = new TerminalClickHistory();
        var failed = Job("failed", DownloadJobState.Failed, "boom");
        var done = Job("done", DownloadJobState.Done);

        history.Remember(failed, canProduceClick: true);
        history.Remember(done, canProduceClick: true);

        Assert.True(history.TryGet("failed", out var failedState, out var failure));
        Assert.Equal(DownloadJobState.Failed, failedState);
        Assert.Same(failed, failure);

        Assert.True(history.TryGet("done", out var doneState, out var doneFailure));
        Assert.Equal(DownloadJobState.Done, doneState);
        Assert.Null(doneFailure);
    }

    [Fact]
    public void IgnoresJobsThatCannotProduceAClickableNotification()
    {
        var history = new TerminalClickHistory();

        history.Remember(Job("other-tab", DownloadJobState.Failed), canProduceClick: false);
        history.Remember(Job("cancelled", DownloadJobState.Cancelled), canProduceClick: true);
        history.Remember(Job("running", DownloadJobState.Downloading), canProduceClick: true);

        Assert.Equal(0, history.Count);
        Assert.False(history.TryGet("other-tab", out _, out _));
        Assert.False(history.TryGet("cancelled", out _, out _));
    }

    [Fact]
    public void FirstTerminalSnapshotWins()
    {
        var history = new TerminalClickHistory();
        history.Remember(Job("job", DownloadJobState.Failed, "first"), canProduceClick: true);
        history.Remember(Job("job", DownloadJobState.Failed, "second"), canProduceClick: true);

        Assert.True(history.TryGet("job", out _, out var failure));
        Assert.Equal("first", failure!.Diagnostic);
    }

    [Fact]
    public void EntriesExpireAfterLifetime()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var history = new TerminalClickHistory(clock);
        history.Remember(Job("job", DownloadJobState.Failed), canProduceClick: true);

        clock.Advance(TerminalClickHistory.Lifetime - TimeSpan.FromMinutes(1));
        Assert.True(history.TryGet("job", out _, out _));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.False(history.TryGet("job", out _, out _));
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void OldestEntriesAreEvictedPastCapacity()
    {
        var history = new TerminalClickHistory();
        for (var i = 0; i <= TerminalClickHistory.MaxEntries; i++)
            history.Remember(Job($"job-{i}", DownloadJobState.Done), canProduceClick: true);

        Assert.Equal(TerminalClickHistory.MaxEntries, history.Count);
        Assert.False(history.TryGet("job-0", out _, out _));
        Assert.True(history.TryGet($"job-{TerminalClickHistory.MaxEntries}", out _, out _));
    }

    [Fact]
    public void StaleQueueNodeDoesNotEvictReRecordedEntry()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var history = new TerminalClickHistory(clock);

        history.Remember(Job("a", DownloadJobState.Done), canProduceClick: true);
        clock.Advance(TerminalClickHistory.Lifetime - TimeSpan.FromMinutes(2));
        for (var i = 0; i < TerminalClickHistory.MaxEntries - 1; i++)
            history.Remember(Job($"b{i}", DownloadJobState.Done), canProduceClick: true);
        Assert.Equal(TerminalClickHistory.MaxEntries, history.Count);

        // "a" expires; the b entries (2 minutes old) do not. Re-recording "a"
        // must enqueue it afresh behind them — its expired queue node must not
        // survive to evict the new entry when capacity is exceeded.
        clock.Advance(TimeSpan.FromMinutes(3));
        history.Remember(Job("a", DownloadJobState.Done), canProduceClick: true);
        history.Remember(Job("z", DownloadJobState.Done), canProduceClick: true);

        Assert.Equal(TerminalClickHistory.MaxEntries, history.Count);
        Assert.True(history.TryGet("a", out _, out _));
        Assert.False(history.TryGet("b0", out _, out _)); // oldest live entry evicted instead
        Assert.True(history.TryGet("b98", out _, out _));
        Assert.True(history.TryGet("z", out _, out _));
    }

    [Fact]
    public void ReRecordedAfterExpiryGetsFreshLifetime()
    {
        var clock = new TestClock(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var history = new TerminalClickHistory(clock);
        history.Remember(Job("a", DownloadJobState.Failed), canProduceClick: true);

        clock.Advance(TerminalClickHistory.Lifetime + TimeSpan.FromMinutes(1));
        history.Remember(Job("a", DownloadJobState.Done), canProduceClick: true);

        Assert.True(history.TryGet("a", out var state, out var failure));
        Assert.Equal(DownloadJobState.Done, state);
        Assert.Null(failure);

        clock.Advance(TerminalClickHistory.Lifetime - TimeSpan.FromMinutes(1));
        Assert.True(history.TryGet("a", out _, out _));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.False(history.TryGet("a", out _, out _));
        Assert.Equal(0, history.Count);
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now += span;
    }
}
