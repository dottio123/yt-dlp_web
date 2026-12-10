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
    private readonly Channel<DownloadJobAttempt> _dispatch = Channel.CreateUnbounded<DownloadJobAttempt>(new() { SingleReader = true, SingleWriter = false });
    private readonly Dictionary<string, DownloadJobAttempt> _attempts = new(StringComparer.Ordinal);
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
            var accepted = _registry.Submit(owner, submissions, clientIp, out var attempts);
            foreach (var attempt in attempts) Queue(attempt, disconnectedToken);
            return accepted;
        }
    }

    public string? Retry(DownloadJobOwner owner, string id, CancellationToken disconnectedToken, bool? useSavedCookies = null)
    {
        lock (_lifecycle)
        {
            if (!_accepting) return null;
            if (!_registry.TryRetry(owner, id, out var replacement, out var attempt, useSavedCookies: useSavedCookies) ||
                replacement is null || attempt is null)
                return null;
            Queue(attempt, disconnectedToken);
            return replacement.Id;
        }
    }

    public bool Cancel(DownloadJobOwner owner, string id) => _registry.TryCancel(owner, id);
    public bool ClearFinished(DownloadJobOwner owner) => _registry.ClearFinished(owner);
    public IReadOnlyList<DownloadJobSnapshot> List(DownloadJobOwner owner) => _registry.List(owner);
    public IReadOnlyList<DownloadJobSnapshot> ListPrunedTerminal(DownloadJobOwner owner) => _registry.ListPrunedTerminal(owner);
    public void MarkTerminalObserved(DownloadJobOwner owner, IReadOnlyList<string> jobIds) => _registry.MarkTerminalObserved(owner, jobIds);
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
            while (_dispatch.Reader.TryRead(out var attempt))
                if (!TryDispatch(attempt))
                    await FinishAsync(attempt, CancelledResult(), skipped: true);
            available = _dispatch.Reader.WaitToReadAsync().AsTask();
        }
        Task[] operations;
        lock (_lifecycle)
            operations = _attempts.Values.Select(attempt => attempt.Operation!).ToArray();
        await Task.WhenAll(operations);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        DownloadJobAttempt[] active;
        lock (_lifecycle)
        {
            _accepting = false;
            _dispatch.Writer.TryComplete();
            active = _attempts.Values.ToArray();
        }
        foreach (var attempt in active)
            if (_registry.ClaimCancellation(attempt.Owner, attempt.Id) is { } claimed)
                _ = claimed.SignalCancellationAsync();
        await base.StopAsync(cancellationToken);
    }

    private void Queue(DownloadJobAttempt attempt, CancellationToken disconnectedToken)
    {
        _attempts.Add(attempt.Id, attempt);
        if (!attempt.KeepRunning)
            attempt.DisconnectRegistration = disconnectedToken.UnsafeRegister(_ => Cancel(attempt.Owner, attempt.Id), null);
        _dispatch.Writer.TryWrite(attempt);
    }

    private bool TryDispatch(DownloadJobAttempt attempt)
    {
        lock (_lifecycle)
        {
            if (!_accepting) return false;
            attempt.Operation = Task.Run(() => RunAsync(attempt));
            return true;
        }
    }

    private async Task RunAsync(DownloadJobAttempt attempt)
    {
        DownloadResult result;
        bool canStart;
        lock (_lifecycle)
            canStart = _accepting && _registry.CanStart(attempt);

        try
        {
            if (canStart)
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var downloads = scope.ServiceProvider.GetRequiredService<IDownloadService>();
                result = await downloads.DownloadAsync(attempt.Request,
                    update => _registry.UpdateProgress(attempt.Owner, attempt.Id, update),
                    attempt.Cancellation, attempt.UseSavedCookies ? attempt.Owner.Id : null);
            }
            else
            {
                result = CancelledResult();
            }
        }
        catch (OperationCanceledException) when (attempt.Cancellation.IsCancellationRequested)
        {
            result = CancelledResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Download worker failed for job {JobId}", attempt.Id);
            result = Failure(FriendlyFailure);
        }

        await FinishAsync(attempt, result, skipped: !canStart);
    }

    private async Task FinishAsync(DownloadJobAttempt attempt, DownloadResult result, bool skipped)
    {
        _registry.Finish(attempt.Owner, attempt.Id, result, explicitlyCancelled: skipped);
        await attempt.DisposeAsync();
        lock (_lifecycle)
            _attempts.Remove(attempt.Id);
    }

    private static DownloadResult CancelledResult() => new() { Success = false, ErrorMessage = "Download cancelled", FriendlyError = "Download cancelled" };
    private static DownloadResult Failure(string message) => new() { Success = false, ErrorMessage = message, FriendlyError = message };
}

internal sealed class DownloadJobAttempt(
    DownloadJobOwner owner, string id, DownloadRequest request, bool useSavedCookies, bool keepRunning) : IAsyncDisposable
{
    private readonly CancellationTokenSource _source = new();
    public DownloadJobOwner Owner { get; } = owner;
    public string Id { get; } = id;
    public DownloadRequest Request { get; } = request;
    public bool UseSavedCookies { get; } = useSavedCookies;
    public bool KeepRunning { get; } = keepRunning;
    public CancellationToken Cancellation => _source.Token;
    public CancellationTokenRegistration DisconnectRegistration { get; set; }
    public Task? Operation { get; set; }

    // Set under the registry lock before signaling outside it.
    public TaskCompletionSource? CancellationFinished { get; set; }

    public void SignalCancellation()
    {
        try { _source.Cancel(); }
        catch (AggregateException) { }
        finally { CancellationFinished!.SetResult(); }
    }

    public async Task SignalCancellationAsync()
    {
        try { await _source.CancelAsync(); }
        catch (AggregateException) { }
        finally { CancellationFinished!.SetResult(); }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectRegistration.DisposeAsync();
        if (CancellationFinished is { } signal)
            await signal.Task;
        _source.Dispose();
    }
}
