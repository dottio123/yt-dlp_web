using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;

namespace yt_dlp_web.Services;

public sealed class DownloadJobRunner : BackgroundService
{
    private const string FriendlyFailure = "Download failed. Please try again.";
    private readonly object _lifecycle = new();
    private readonly DownloadJobRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DownloadJobRunner> _logger;
    private readonly TimeProvider _clock;
    private readonly Channel<WorkItem> _dispatch = Channel.CreateUnbounded<WorkItem>(new() { SingleReader = true, SingleWriter = false });
    private readonly ConcurrentDictionary<string, Task> _operations = new(StringComparer.Ordinal);
    private bool _accepting = true;

    public DownloadJobRunner(DownloadJobRegistry registry, IServiceScopeFactory scopeFactory,
        ILogger<DownloadJobRunner> logger, TimeProvider? clock = null)
    {
        _registry = registry;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
    }

    public DownloadJobAdmission Submit(DownloadJobOwner owner, IReadOnlyList<DownloadJobSubmission> submissions,
        string? clientIp, CancellationToken disconnectedToken)
    {
        lock (_lifecycle)
        {
            if (!_accepting)
                return new(false, "Download queue is shutting down.", Array.Empty<DownloadJobSnapshot>());
            var accepted = _registry.Submit(owner, submissions, clientIp);
            if (!accepted.Accepted) return accepted;
            foreach (var job in accepted.Jobs) Queue(owner, job.Id, disconnectedToken);
            return accepted;
        }
    }

    public bool Retry(DownloadJobOwner owner, string id, CancellationToken disconnectedToken)
    {
        lock (_lifecycle)
        {
            if (!_accepting || !_registry.TryRetry(owner, id, out var job) || job is null) return false;
            Queue(owner, job.Id, disconnectedToken);
            return true;
        }
    }

    public bool Cancel(DownloadJobOwner owner, string id) => _registry.TryCancel(owner, id);
    public bool ClearFinished(DownloadJobOwner owner) => _registry.ClearFinished(owner);
    public IReadOnlyList<DownloadJobSnapshot> List(DownloadJobOwner owner) => _registry.List(owner);
    public void OpenPage(DownloadJobOwner owner) => _registry.RecordPageOpened(owner);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), _clock);
        var tick = timer.WaitForNextTickAsync().AsTask();
        var available = _dispatch.Reader.WaitToReadAsync().AsTask();
        while (true)
        {
            if (await Task.WhenAny(available, tick) == tick)
            {
                if (!await tick) break;
                _registry.SweepIdle();
                tick = timer.WaitForNextTickAsync().AsTask();
                continue;
            }
            if (!await available) break;
            while (_dispatch.Reader.TryRead(out var work)) Start(work);
            available = _dispatch.Reader.WaitToReadAsync().AsTask();
        }
        while (!_operations.IsEmpty)
            await Task.WhenAll(_operations.Values.ToArray());
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        WorkItem[] active;
        lock (_lifecycle)
        {
            _accepting = false;
            _dispatch.Writer.TryComplete();
            active = _workItems.Values.ToArray();
        }
        foreach (var item in active) item.Cancel(explicitCancellation: true);
        await base.StopAsync(cancellationToken);
    }

    private readonly ConcurrentDictionary<string, WorkItem> _workItems = new(StringComparer.Ordinal);

    private void Queue(DownloadJobOwner owner, string id, CancellationToken disconnectedToken)
    {
        if (!_registry.TryGetExecution(owner, id, out var execution) || execution is null)
        {
            _registry.Finish(owner, id, Failure(FriendlyFailure), explicitlyCancelled: false);
            return;
        }
        var cts = execution.KeepRunning && !execution.IsTabScoped
            ? new CancellationTokenSource()
            : CancellationTokenSource.CreateLinkedTokenSource(disconnectedToken);
        var work = new WorkItem(owner, execution, cts);
        _workItems[id] = work;
        _registry.SetCancelCallback(owner, id, () => work.Cancel(explicitCancellation: true));
        if (!_dispatch.Writer.TryWrite(work))
        {
            _registry.Finish(owner, id, CancelledResult(), explicitlyCancelled: true);
            _workItems.TryRemove(id, out _);
            work.Dispose();
        }
    }

    private void Start(WorkItem work)
    {
        if (work.Cancellation.IsCancellationRequested)
        {
            _registry.Finish(work.Owner, work.Id, CancelledResult(), explicitlyCancelled: true);
            _workItems.TryRemove(work.Id, out _);
            work.Dispose();
            return;
        }
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _operations[work.Id] = done.Task;
        _ = Task.Run(async () =>
        {
            try { await RunAsync(work); }
            finally
            {
                _workItems.TryRemove(work.Id, out _);
                work.Dispose();
                _operations.TryRemove(work.Id, out _);
                done.TrySetResult();
            }
        });
    }

    private async Task RunAsync(WorkItem work)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var downloads = scope.ServiceProvider.GetRequiredService<IDownloadService>();
            var result = await downloads.DownloadAsync(work.Execution.Request,
                update => _registry.UpdateProgress(work.Owner, work.Id, update),
                work.Cancellation, work.Execution.UseSavedCookies ? work.Owner.Id : null);
            _registry.Finish(work.Owner, work.Id, result, work.ExplicitCancellation || work.Cancellation.IsCancellationRequested);
        }
        catch (OperationCanceledException) when (work.Cancellation.IsCancellationRequested)
        {
            _registry.Finish(work.Owner, work.Id, CancelledResult(), explicitlyCancelled: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Download worker failed for job {JobId}", work.Id);
            _registry.Finish(work.Owner, work.Id, Failure(FriendlyFailure), explicitlyCancelled: false);
        }
    }

    private static DownloadResult CancelledResult() => new() { Success = false, ErrorMessage = "Download cancelled", FriendlyError = "Download cancelled" };
    private static DownloadResult Failure(string message) => new() { Success = false, ErrorMessage = message, FriendlyError = message };

    private sealed class WorkItem(DownloadJobOwner owner, DownloadJobExecution execution, CancellationTokenSource cancellation) : IDisposable
    {
        private int _explicitCancellation;
        public DownloadJobOwner Owner { get; } = owner;
        public DownloadJobExecution Execution { get; } = execution;
        public string Id => Execution.Id;
        public CancellationTokenSource Source { get; } = cancellation;
        public CancellationToken Cancellation => Source.Token;
        public bool ExplicitCancellation => Volatile.Read(ref _explicitCancellation) != 0;
        public void Cancel(bool explicitCancellation)
        {
            if (explicitCancellation) Interlocked.Exchange(ref _explicitCancellation, 1);
            try { Source.Cancel(); }
            catch (ObjectDisposedException) { }
            catch (AggregateException) { }
        }
        public void Dispose() => Source.Dispose();
    }
}
