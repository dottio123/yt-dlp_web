namespace yt_dlp_web.Services;

using Microsoft.Extensions.Options;

public sealed class DownloadLimiter
{
    private readonly SemaphoreSlim? _semaphore;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _activeTokens = new();
    public IReadOnlyCollection<string> ActiveTokens => _activeTokens.Keys.ToArray();

    public void Register(string token) => _activeTokens.TryAdd(token, 0);
    public void Unregister(string token) => _activeTokens.TryRemove(token, out _);

    public DownloadLimiter(IOptions<YtDlpOptions> options)
    {
        var max = options.Value.MaxConcurrentDownloads;
        if (max > 0)
        {
            _semaphore = new SemaphoreSlim(max, max);
        }
    }

    public bool IsSaturated => _semaphore != null && _semaphore.CurrentCount == 0;

    public async Task WaitAsync(CancellationToken ct)
    {
        if (_semaphore != null)
        {
            await _semaphore.WaitAsync(ct);
        }
    }

    public void Release()
    {
        _semaphore?.Release();
    }
}
