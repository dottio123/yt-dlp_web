using System.Collections.Concurrent;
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
        var runner = Runner(provider);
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
        var runner = Runner(provider);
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
    public async Task RetryUsesStoredRequestAndAdmissionClosesOnShutdown()
    {
        var harness = new Harness { FailFirst = true };
        await using var provider = Provider(harness);
        var runner = Runner(provider);
        await runner.StartAsync(CancellationToken.None);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var accepted = runner.Submit(owner, [new(new DownloadRequest { Url = "retry:video" })], "192.0.2.9", CancellationToken.None);
        var first = Assert.Single(accepted.Jobs).Id;
        Assert.Equal(DownloadJobState.Failed, await harness.WaitTerminal(runner, owner, first));
        Assert.True(runner.Retry(owner, first, CancellationToken.None));
        await WaitFor(() => runner.List(owner).Single().State == DownloadJobState.Done);
        Assert.Equal("retry:video", Assert.Single(runner.List(owner)).Url);
        await runner.StopAsync(CancellationToken.None);
        Assert.False(runner.Submit(owner, [new(new DownloadRequest { Url = "late" })], null, CancellationToken.None).Accepted);
    }

    private static ServiceProvider Provider(Harness harness) => new ServiceCollection()
        .AddLogging()
        .AddSingleton(harness)
        .AddScoped<IDownloadService>(_ => { Interlocked.Increment(ref harness.CreatedScopes); return new FakeDownloadService(harness); })
        .BuildServiceProvider();

    private static DownloadJobRunner Runner(IServiceProvider provider) =>
        new(new DownloadJobRegistry(), provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<DownloadJobRunner>>());

    private static async Task WaitFor(Func<bool> condition)
    {
        var until = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (!condition() && DateTime.UtcNow < until) await Task.Delay(10);
        Assert.True(condition(), "Condition was not reached before timeout.");
    }

    private sealed class Harness
    {
        private readonly ConcurrentDictionary<string, TaskCompletionSource> _started = new();
        private readonly ConcurrentDictionary<string, TaskCompletionSource> _release = new();
        private readonly ConcurrentDictionary<string, int> _attempts = new();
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
            await WaitFor(() => runner.List(owner).SingleOrDefault(job => job.Id == id)?.State is DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled);
            return Assert.Single(runner.List(owner), job => job.Id == id).State;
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
                Started(url).TrySetResult();
                try { await ReleaseSignal(url).Task.WaitAsync(cancellationToken); }
                catch (OperationCanceledException) { return new() { ErrorMessage = "Download cancelled" }; }
                return new() { Success = true, Url = url, File = "done.mp4" };
            }
            if (FailFirst && _attempts.AddOrUpdate(url, 1, (_, count) => count + 1) == 1)
                return new() { ErrorMessage = "synthetic failure" };
            return new() { Success = true, Url = url, File = "done.mp4" };
        }
        private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class FakeDownloadService(Harness harness) : IDownloadService, IDisposable
    {
        public Task<DownloadResult> DownloadAsync(DownloadRequest request, Action<DownloadProgressUpdate>? onProgress = null,
            CancellationToken cancellationToken = default, string? browserId = null) =>
            harness.Run(request, onProgress, cancellationToken, browserId);
        public void Dispose() => Interlocked.Increment(ref harness.DisposedScopes);
    }
}
