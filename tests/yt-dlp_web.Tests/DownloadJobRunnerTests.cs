using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadJobRunnerTests
{
    [Fact]
    public async Task RunsInFreshScopesAndHonorsCircuitOptInAndTabOwnership()
    {
        var harness = new Harness();
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("secure-browser-id");
        using var disconnected = new CancellationTokenSource();
        using var optedOutDisconnect = new CancellationTokenSource();
        var accepted = runner.Submit(owner,
        [
            new(new DownloadRequest { Url = "hold:disconnect" }),
            new(new DownloadRequest { Url = "hold:keep" }, KeepRunning: true)
        ], "192.0.2.1", disconnected.Token);
        Assert.True(accepted.Accepted);
        await harness.WaitStarted("hold:disconnect");
        await harness.WaitStarted("hold:keep");
        disconnected.Cancel();
        Assert.Equal(DownloadJobState.Cancelled, await harness.WaitTerminal(runner, owner, accepted.Jobs[0].Id));
        Assert.Equal(DownloadJobState.Downloading, Assert.Single(runner.List(owner), item => item.Id == accepted.Jobs[1].Id).State);
        harness.Release("hold:keep");
        Assert.Equal(DownloadJobState.Done, await harness.WaitTerminal(runner, owner, accepted.Jobs[1].Id));

        var tab = DownloadJobOwner.NewTab();
        var tabDownload = runner.Submit(tab,
            [new(new DownloadRequest { Url = "hold:tab" }, UseSavedCookies: true, KeepRunning: true)],
            "192.0.2.2", optedOutDisconnect.Token);
        await harness.WaitStarted("hold:tab");
        optedOutDisconnect.Cancel();
        Assert.Equal(DownloadJobState.Cancelled, await harness.WaitTerminal(runner, tab, Assert.Single(tabDownload.Jobs).Id));
        Assert.Null(harness.BrowserIds.Last());
        Assert.Equal(3, harness.CreatedScopes);
        Assert.Equal(3, harness.DisposedScopes);
        Assert.All(harness.ClientIps, ip => Assert.Contains(ip, new[] { "192.0.2.1", "192.0.2.2" }));
        await runner.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ManualCancelAndShutdownSettleAcceptedWork()
    {
        var harness = new Harness();
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var accepted = runner.Submit(owner, [new(new DownloadRequest { Url = "hold:manual" })], null, CancellationToken.None);
        var id = Assert.Single(accepted.Jobs).Id;
        await harness.WaitStarted("hold:manual");
        Assert.True(runner.Cancel(owner, id));
        Assert.Equal(DownloadJobState.Cancelled, await harness.WaitTerminal(runner, owner, id));

        var shutdown = runner.Submit(owner, [new(new DownloadRequest { Url = "hold:shutdown" })], null, CancellationToken.None);
        var shutdownId = Assert.Single(shutdown.Jobs).Id;
        await harness.WaitStarted("hold:shutdown");
        await runner.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(DownloadJobState.Cancelled, Assert.Single(runner.List(owner), job => job.Id == shutdownId).State);
    }

    [Fact]
    public async Task ShutdownSignalsAllAttemptsAndHonorsHostDeadline()
    {
        const string first = "hold:first";
        const string second = "hold:second";
        var harness = new Harness();
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var jobs = runner.Submit(owner,
            [new(new() { Url = first }), new(new() { Url = second }, KeepRunning: true)], null, CancellationToken.None).Jobs;
        await Task.WhenAll(harness.WaitStarted(first), harness.WaitStarted(second));

        using var release = new ManualResetEventSlim();
        var firstSignal = NewSignal();
        var secondSignal = NewSignal();
        using var firstRegistration = harness.Tokens[first].Register(() =>
        {
            firstSignal.SetResult();
            release.Wait();
        });
        using var secondRegistration = harness.Tokens[second].Register(() =>
        {
            secondSignal.SetResult();
            release.Wait();
        });
        using var deadline = new CancellationTokenSource();
        var stop = Task.Run(() => runner.StopAsync(deadline.Token));
        try
        {
            await Task.WhenAll(firstSignal.Task, secondSignal.Task).WaitAsync(TestDeadline);
            Assert.False(stop.IsCompleted);
            deadline.Cancel();
            await stop.WaitAsync(TestDeadline);
            Assert.False(runner.ExecuteTask!.IsCompleted);
        }
        finally
        {
            release.Set();
            await stop.WaitAsync(TestDeadline);
            await runner.ExecuteTask!.WaitAsync(TestDeadline);
        }

        foreach (var job in jobs)
            Assert.Equal(DownloadJobState.Cancelled, await harness.WaitTerminal(runner, owner, job.Id));
    }

    [Fact]
    public async Task RetryUsesStoredRequestAndAdmissionClosesOnShutdown()
    {
        var harness = new Harness { FailFirst = true };
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var accepted = runner.Submit(owner,
            [new(new DownloadRequest { Url = "retry:video", ClientIp = "spoofed" })],
            "192.0.2.9", CancellationToken.None);
        var first = Assert.Single(accepted.Jobs).Id;
        Assert.Equal(DownloadJobState.Failed, await harness.WaitTerminal(runner, owner, first));
        var retryId = runner.Retry(owner, first, CancellationToken.None);
        Assert.NotNull(retryId);
        var retry = Assert.Single(runner.List(owner));
        Assert.Equal(retryId, retry.Id);
        Assert.Equal(DownloadJobState.Done, await harness.WaitTerminal(runner, owner, retry.Id));
        Assert.Equal("retry:video", retry.Url);
        Assert.Equal(new[] { "192.0.2.9", "192.0.2.9" }, harness.ClientIps);
        await runner.StopAsync(CancellationToken.None);
        Assert.False(runner.Submit(owner, [new(new DownloadRequest { Url = "late" })], null, CancellationToken.None).Accepted);
        Assert.Null(runner.Retry(owner, first, CancellationToken.None));
    }

    [Fact]
    public async Task RetryReturnsTheReplacementIdAndOnlyOneClaimWins()
    {
        var harness = new Harness { FailFirst = true };
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var first = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = "retry:atomic" })], null, CancellationToken.None).Jobs).Id;
        Assert.Equal(DownloadJobState.Failed, await harness.WaitTerminal(runner, owner, first));

        var claims = new ConcurrentQueue<string?>();
        await Task.WhenAll(
            Task.Run(() => claims.Enqueue(runner.Retry(owner, first, CancellationToken.None))),
            Task.Run(() => claims.Enqueue(runner.Retry(owner, first, CancellationToken.None))));

        var winner = Assert.Single(claims, id => id is not null);
        Assert.Single(claims, id => id is null);
        Assert.Equal(winner, Assert.Single(runner.List(owner)).Id);
        Assert.Equal(DownloadJobState.Done, await harness.WaitTerminal(runner, owner, winner!));
    }

    [Fact]
    public async Task RetryCanEnableSavedCookiesForTheReplacement()
    {
        var harness = new Harness { FailFirst = true };
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var first = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = "retry:cookies" }, UseSavedCookies: false)], null, CancellationToken.None).Jobs).Id;
        Assert.Equal(DownloadJobState.Failed, await harness.WaitTerminal(runner, owner, first));

        var replacementId = runner.Retry(owner, first, CancellationToken.None, useSavedCookies: true);
        Assert.NotNull(replacementId);
        Assert.Equal(DownloadJobState.Done, await harness.WaitTerminal(runner, owner, replacementId!));
        Assert.Equal(new string?[] { null, "browser" }, harness.BrowserIds.ToArray());
    }

    [Fact]
    public async Task RetryReturnsNullWhenTheRowWasCleared()
    {
        var harness = new Harness { FailFirst = true };
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var first = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = "retry:cleared" })], null, CancellationToken.None).Jobs).Id;
        Assert.Equal(DownloadJobState.Failed, await harness.WaitTerminal(runner, owner, first));

        Assert.True(runner.ClearFinished(owner));
        Assert.Null(runner.Retry(owner, first, CancellationToken.None, useSavedCookies: true));
    }

    [Fact]
    public async Task ShutdownDiscardsBufferedJobs()
    {
        var harness = new Harness();
        await using var provider = Provider(harness);
        using var dispatchClock = new GatedTimerClock();
        using var runner = Runner(provider, harness.Clock, dispatchClock);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var start = Task.Run(() => runner.StartAsync(CancellationToken.None));
        try
        {
            await dispatchClock.Entered.Task.WaitAsync(TestDeadline);
            var queued = runner.Submit(owner, [new(new() { Url = "buffered" })], null, CancellationToken.None);
            Assert.True(queued.Accepted);
            await runner.StopAsync(CancellationToken.None).WaitAsync(TestDeadline);
        }
        finally
        {
            dispatchClock.Release.Set();
        }
        await start.WaitAsync(TestDeadline);
        await runner.ExecuteTask!.WaitAsync(TestDeadline);
        Assert.Equal(DownloadJobState.Cancelled, Assert.Single(runner.List(owner)).State);
        Assert.Equal(0, harness.CreatedScopes);
    }

    [Theory]
    [InlineData("manual", DownloadJobState.Done)]
    [InlineData("disconnect", DownloadJobState.Failed)]
    [InlineData("shutdown", DownloadJobState.Cancelled)]
    public async Task CancellationKeepsWorkerTrackedUntilSignalReturns(string signal, DownloadJobState expected)
    {
        const string url = "hold:race";
        var harness = new Harness
        {
            GatedResult = new()
            {
                Success = expected == DownloadJobState.Done,
                TimedOut = expected == DownloadJobState.Failed,
                ErrorMessage = expected == DownloadJobState.Failed ? "Download timed out" : null
            }
        };
        await using var provider = Provider(harness);
        using var runner = Runner(provider, harness.Clock);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        using var disconnect = new CancellationTokenSource();
        var job = Assert.Single(runner.Submit(owner, [new(new() { Url = url })], null, disconnect.Token).Jobs);
        await harness.WaitStarted(url);

        var signaling = NewSignal();
        using var releaseSignal = new ManualResetEventSlim();
        using var registration = harness.Tokens[url].Register(() =>
        {
            signaling.SetResult();
            releaseSignal.Wait(TestDeadline);
        });
        var cancellation = Task.Run(async () =>
        {
            switch (signal)
            {
                case "manual": Assert.True(runner.Cancel(owner, job.Id)); break;
                case "disconnect": disconnect.Cancel(); break;
                case "shutdown": await runner.StopAsync(CancellationToken.None); break;
            }
        });
        try
        {
            await signaling.Task.WaitAsync(TestDeadline);
            harness.Release(url);
            Assert.Equal(expected, await harness.WaitTerminal(runner, owner, job.Id));
            Assert.False(runner.Cancel(owner, job.Id));
            var drain = signal == "shutdown" ? cancellation : runner.StopAsync(CancellationToken.None);
            Assert.False(drain.IsCompleted);
            releaseSignal.Set();
            await drain.WaitAsync(TestDeadline);
        }
        finally
        {
            releaseSignal.Set();
        }
        await cancellation.WaitAsync(TestDeadline);
    }

    private static ServiceProvider Provider(Harness harness) => new ServiceCollection()
        .AddLogging()
        .AddSingleton(harness)
        .AddScoped<IDownloadService>(_ => { Interlocked.Increment(ref harness.CreatedScopes); return new FakeDownloadService(harness); })
        .BuildServiceProvider();

    internal static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(10);

    internal static DownloadJobRunner Runner(IServiceProvider provider, ObservingClock clock, TimeProvider? dispatchClock = null) =>
        new(new DownloadJobRegistry(clock), provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<DownloadJobRunner>>(), dispatchClock);

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal sealed class ObservingClock : TimeProvider
    {
        private readonly Channel<bool> _changes = Channel.CreateUnbounded<bool>();

        public override DateTimeOffset GetUtcNow()
        {
            _changes.Writer.TryWrite(true);
            return base.GetUtcNow();
        }

        public async Task<DownloadJobSnapshot> WaitForRow(DownloadJobRunner runner, DownloadJobOwner owner,
            string id, Func<DownloadJobSnapshot, bool> condition)
        {
            using var timeout = new CancellationTokenSource(TestDeadline);
            while (true)
            {
                var row = Assert.Single(runner.List(owner), job => job.Id == id);
                if (condition(row)) return row;
                await _changes.Reader.ReadAsync(timeout.Token);
            }
        }

        public Task<DownloadJobSnapshot> WaitTerminal(DownloadJobRunner runner, DownloadJobOwner owner, string id) =>
            WaitForRow(runner, owner, id, row => row.State is DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled);
    }

    private sealed class GatedTimerClock : TimeProvider, IDisposable
    {
        public TaskCompletionSource Entered { get; } = NewSignal();
        public ManualResetEventSlim Release { get; } = new();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Entered.SetResult();
            Assert.True(Release.Wait(TestDeadline));
            return base.CreateTimer(callback, state, dueTime, period);
        }

        public void Dispose() => Release.Dispose();
    }

    private sealed class Harness
    {
        private readonly ConcurrentDictionary<string, TaskCompletionSource> _started = new();
        private readonly ConcurrentDictionary<string, TaskCompletionSource> _release = new();
        private readonly ConcurrentDictionary<string, int> _attempts = new();
        public ObservingClock Clock { get; } = new();
        public ConcurrentDictionary<string, CancellationToken> Tokens { get; } = new();
        public DownloadResult? GatedResult { get; init; }
        public ConcurrentQueue<string?> BrowserIds { get; } = new();
        public ConcurrentQueue<string?> ClientIps { get; } = new();
        public int CreatedScopes;
        public int DisposedScopes;
        public bool FailFirst;
        public TaskCompletionSource Started(string key) => _started.GetOrAdd(key, _ => NewSignal());
        public TaskCompletionSource ReleaseSignal(string key) => _release.GetOrAdd(key, _ => NewSignal());
        public Task WaitStarted(string key) => Started(key).Task.WaitAsync(TimeSpan.FromSeconds(5));
        public void Release(string key) => ReleaseSignal(key).TrySetResult();
        public async Task<DownloadJobState> WaitTerminal(DownloadJobRunner runner, DownloadJobOwner owner, string id)
        {
            return (await Clock.WaitTerminal(runner, owner, id)).State;
        }
        public async Task<DownloadResult> Run(DownloadRequest request, Action<DownloadProgressUpdate>? progress,
            CancellationToken cancellationToken, string? browserId)
        {
            BrowserIds.Enqueue(browserId);
            ClientIps.Enqueue(request.ClientIp);
            progress?.Invoke(new() { IsAcquired = true, StatusMessage = "acquired" });
            var url = request.Url ?? "";
            if (url.StartsWith("hold:", StringComparison.Ordinal))
            {
                Tokens[url] = cancellationToken;
                Started(url).TrySetResult();
                if (GatedResult is { } result)
                {
                    await ReleaseSignal(url).Task;
                    return result;
                }
                try { await ReleaseSignal(url).Task.WaitAsync(cancellationToken); }
                catch (OperationCanceledException) { return new() { ErrorMessage = "Download cancelled" }; }
                return new() { Success = true, Url = url, File = "done.mp4" };
            }
            if (FailFirst && _attempts.AddOrUpdate(url, 1, (_, count) => count + 1) == 1)
                return new() { ErrorMessage = "synthetic failure" };
            return new() { Success = true, Url = url, File = "done.mp4" };
        }
    }

    private sealed class FakeDownloadService(Harness harness) : IDownloadService, IDisposable
    {
        public Task<DownloadResult> DownloadAsync(DownloadRequest request, Action<DownloadProgressUpdate>? onProgress = null,
            CancellationToken cancellationToken = default, string? browserId = null) =>
            harness.Run(request, onProgress, cancellationToken, browserId);
        public void Dispose() => Interlocked.Increment(ref harness.DisposedScopes);
    }
}
