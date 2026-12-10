namespace yt_dlp_web.Services;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Options;

public sealed class MediaDetailsService : IMediaDetailsService
{
    private const int CacheCap = 2000;
    private const int TimeoutSeconds = 10;

    private readonly IMediaDetailsRunner _runner;
    private readonly ILogger<MediaDetailsService> _logger;
    private readonly string _ffprobePath;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _semaphore = new(2, 2);
    private readonly int _cacheCap;
    private bool _ffprobeMissingLogged;

    private sealed record CacheEntry(MediaDetails? Details, DateTime InsertedAt);

    public MediaDetailsService(IMediaDetailsRunner runner, IOptions<YtDlpOptions> options, ILogger<MediaDetailsService> logger)
        : this(runner, options, logger, CacheCap) { }

    internal MediaDetailsService(IMediaDetailsRunner runner, IOptions<YtDlpOptions> options, ILogger<MediaDetailsService> logger, int cacheCap)
    {
        _runner = runner;
        _logger = logger;
        _ffprobePath = ResolveFfprobePath(options.Value);
        _cacheCap = cacheCap;
    }

    public async Task<MediaDetails?> GetAsync(string fullPath, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(fullPath))
            return null;

        FileInfo? info;
        try
        {
            info = new FileInfo(fullPath);
            if (!info.Exists)
                return null;
        }
        catch
        {
            return null;
        }

        var key = $"{fullPath}|{info.Length}|{info.LastWriteTimeUtc:O}";

        if (_cache.TryGetValue(key, out var entry))
            return entry.Details;

        await _semaphore.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(key, out entry))
                return entry.Details;

            var details = await ProbeAsync(fullPath, ct);

            _cache[key] = new CacheEntry(details, DateTimeOffset.UtcNow.DateTime);
            EvictIfOverCap();

            return details;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<MediaDetails?> ProbeAsync(string fullPath, CancellationToken ct)
    {
        var arguments = new List<string>
        {
            "-v", "error",
            "-print_format", "json",
            // Use unrestricted stream entries (all stream fields) so `disposition.attached_pic` is
            // emitted and embedded cover art (e.g. on .mp3/.m4a) can be skipped. Restricting
            // stream to specific fields drops the disposition object entirely.
            "-show_entries", "format=duration:stream",
            "-i", fullPath
        };

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

        string? json;
        try
        {
            json = await _runner.RunAsync(_ffprobePath, arguments, linked.Token).WaitAsync(linked.Token);
        }
        catch (OperationCanceledException) when (timeoutCts.Token.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            _logger.LogWarning("ffprobe timed out for {Path}", fullPath);
            return null;
        }
        catch (OperationCanceledException)
        {
            // Caller cancelled (refresh/dispose); not an error.
            return null;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode is 2 or 123 or 126)
        {
            // Executable not found (ffprobe missing): log once, never per-file.
            if (!_ffprobeMissingLogged)
            {
                _ffprobeMissingLogged = true;
                _logger.LogWarning(ex, "ffprobe not found at {Path}; media details will be unavailable", _ffprobePath);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ffprobe failed for {Path}", fullPath);
            return null;
        }

        if (string.IsNullOrWhiteSpace(json))
            return null;

        return MediaDetailsFormatter.Parse(json);
    }

    private void EvictIfOverCap()
    {
        if (_cache.Count <= _cacheCap)
            return;

        var oldest = _cache.OrderBy(kvp => kvp.Value.InsertedAt).First().Key;
        _cache.TryRemove(oldest, out _);
    }

    private static string ResolveFfprobePath(YtDlpOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.FfprobePath))
            return options.FfprobePath;

        if (OperatingSystem.IsWindows())
        {
            var tools = Path.Combine(AppContext.BaseDirectory, "tools", "ffprobe.exe");
            if (File.Exists(tools))
                return tools;
        }

        return "ffprobe";
    }
}
