namespace yt_dlp_web.Components.Home;

/// <summary>
/// Polls the queue snapshots on a fixed interval. <see cref="DisposeAsync"/> cancels the wait and
/// joins the loop, so the component never touches the renderer once it has been disposed.
/// </summary>
public sealed class DownloadQueueRefresh(Func<Task> onTick, TimeSpan interval) : IAsyncDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private Task? _task;
    private int _disposed;

    public bool IsRunning => _task is not null;

    public void Start()
    {
        if (_task is not null || Volatile.Read(ref _disposed) != 0) return;
        var token = _cts.Token;
        _task = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(interval, token);
                    if (token.IsCancellationRequested) break;
                    await onTick();
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }, token);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _cts.Cancel();
        if (_task is { } task)
        {
            try
            {
                await task;
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
        }
        _cts.Dispose();
    }
}
