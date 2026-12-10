using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public record MediaPreview(string? Title, string? Channel, double? Duration, string? Thumbnail, bool IsLive, IReadOnlyList<int> Heights, int? MaxHeight);

public static class MediaPreviewParser
{
    public static MediaPreview Parse(ReadOnlySpan<byte> json)
    {
        using var document = JsonDocument.Parse(json.ToArray());
        var root = document.RootElement;
        var heights = new List<int>();
        if (root.TryGetProperty("formats", out var formats) && formats.ValueKind == JsonValueKind.Array)
        {
            foreach (var format in formats.EnumerateArray())
            {
                if (!format.TryGetProperty("vcodec", out var codec) || codec.ValueKind != JsonValueKind.String || codec.GetString() == "none") continue;
                if (format.TryGetProperty("height", out var height) && height.ValueKind == JsonValueKind.Number && height.TryGetInt32(out var value) && value > 0) heights.Add(value);
            }
        }
        var distinctHeights = heights.Distinct().Order().ToArray();
        var thumbnail = GetString(root, "thumbnail");
        if (!Uri.TryCreate(thumbnail, UriKind.Absolute, out var thumbUri) || thumbUri.Scheme is not ("http" or "https")) thumbnail = null;
        return new MediaPreview(GetString(root, "title"), GetString(root, "channel") ?? GetString(root, "uploader"),
            root.TryGetProperty("duration", out var duration) && duration.ValueKind == JsonValueKind.Number ? duration.GetDouble() : null,
            thumbnail, root.TryGetProperty("is_live", out var live) && live.ValueKind == JsonValueKind.True,
            distinctHeights, distinctHeights.Length == 0 ? null : distinctHeights.Max());
    }

    private static string? GetString(JsonElement root, string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

public static class PreviewQuality
{
    public static bool IsEnabled(string option, int? maxHeight) => option is "best" or "smallest" || maxHeight is null || !int.TryParse(option, out var height) || height <= maxHeight;
    public static string Resolve(string saved, int? maxHeight) => IsEnabled(saved, maxHeight) ? saved : "best";
}

public sealed class PreviewCache(TimeProvider? timeProvider = null, int capacity = 200)
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly Dictionary<(string Url, string? BrowserId), (DateTimeOffset At, MediaPreview Value)> _items = new();
    private readonly object _gate = new();

    public bool TryGet(string url, string? browserId, out MediaPreview? preview)
    {
        lock (_gate)
        {
            if (_items.TryGetValue((url, browserId), out var entry) && _time.GetUtcNow() - entry.At < TimeSpan.FromMinutes(10))
            { preview = entry.Value; return true; }
            preview = null;
            return false;
        }
    }

    public void Set(string url, string? browserId, MediaPreview preview)
    {
        lock (_gate)
        {
            foreach (var expired in _items.Where(entry => _time.GetUtcNow() - entry.Value.At >= TimeSpan.FromMinutes(10)).Select(entry => entry.Key).ToArray()) _items.Remove(expired);
            if (_items.Count >= capacity) _items.Remove(_items.Keys.First());
            _items[(url, browserId)] = (_time.GetUtcNow(), preview);
        }
    }
}

public interface IMediaPreviewService
{
    Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default);
}

public sealed class MediaPreviewService : IMediaPreviewService
{
    private readonly IOptions<YtDlpOptions> _options;
    private readonly ICookieStore _cookies;
    private readonly ILogger<MediaPreviewService> _logger;
    private readonly SemaphoreSlim _slots = new(3);
    private readonly PreviewCache _cache;

    public MediaPreviewService(IOptions<YtDlpOptions> options, ICookieStore cookies, ILogger<MediaPreviewService> logger, TimeProvider? timeProvider = null)
    { _options = options; _cookies = cookies; _logger = logger; _cache = new PreviewCache(timeProvider); }

    public async Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
            (!_options.Value.AllowPrivateNetworkUrls && YtDlpArguments.IsPrivateNetworkAddress(uri))) return null;
        var yt = CookieStore.IsDomain(uri.IdnHost.TrimEnd('.'), "youtube.com") || uri.IdnHost.Equals("youtu.be", StringComparison.OrdinalIgnoreCase);
        var cookieBrowser = useCookies && yt ? browserId : null;
        var key = (uri.AbsoluteUri, cookieBrowser);
        if (_cache.TryGet(key.Item1, key.cookieBrowser, out var cached)) return cached;
        await _slots.WaitAsync(cancellationToken);
        try
        {
            // A request ahead of this one may have populated the same key while this
            // request waited for a slot; do not launch another process for it.
            if (_cache.TryGet(key.Item1, key.cookieBrowser, out cached)) return cached;
            CookieCheckout? checkout = null;
            if (cookieBrowser is not null)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                wait.CancelAfter(TimeSpan.FromMilliseconds(100));
                try { checkout = await _cookies.CheckoutAsync(cookieBrowser, wait.Token); }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
            }
            using (checkout)
            using (var linked = checkout is null ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, checkout.Revoked))
            {
                linked.CancelAfter(TimeSpan.FromSeconds(30));
                // The cache may also have been populated while waiting for checkout.
                if (_cache.TryGet(key.Item1, key.cookieBrowser, out cached)) return cached;
                if (checkout is not null && uri.Scheme == "http") uri = new UriBuilder(uri) { Scheme = "https", Port = -1 }.Uri;
                var deno = _options.Value.DenoPath;
                var psi = new ProcessStartInfo { FileName = _options.Value.ResolveExecutablePath(), UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                foreach (var arg in YtDlpArguments.BuildPreview(uri, !string.IsNullOrWhiteSpace(deno) && File.Exists(deno) ? deno : null, checkout?.Path)) psi.ArgumentList.Add(arg);
                if (!string.IsNullOrWhiteSpace(deno) && Path.GetDirectoryName(deno) is { Length: > 0 } dir) psi.Environment["PATH"] = dir + Path.PathSeparator + (Environment.GetEnvironmentVariable("PATH") ?? "");
                using var process = Process.Start(psi);
                if (process is null) return null;
                using var output = new MemoryStream();
                var stdout = ReadBoundedAsync(process.StandardOutput.BaseStream, output, 20 * 1024 * 1024, linked.Token);
                var stderr = DrainBoundedAsync(process.StandardError, 64 * 1024, linked.Token);
                var exit = process.WaitForExitAsync(linked.Token);
                try { await AwaitFaultFirstAsync([stdout, stderr, exit]); }
                catch
                {
                    try { process.Kill(true); } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
                    throw;
                }
                if (process.ExitCode != 0) return null;
                var result = MediaPreviewParser.Parse(output.ToArray());
                _cache.Set(key.Item1, key.cookieBrowser, result);
                return result;
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or InvalidDataException or JsonException or Win32Exception or InvalidOperationException)
        {
            if (cancellationToken.IsCancellationRequested) return null;
            _logger.LogWarning("Media preview failed ({FailureType}).", ex.GetType().Name);
            return null;
        }
        finally { _slots.Release(); }
    }

    private static async Task AwaitFaultFirstAsync(Task[] tasks)
    {
        var remaining = tasks.ToList();
        while (remaining.Count > 0)
        {
            var finished = await Task.WhenAny(remaining);
            await finished;
            remaining.Remove(finished);
        }
    }

    private static async Task ReadBoundedAsync(Stream source, Stream destination, int limit, CancellationToken token)
    {
        var buffer = new byte[8192];
        int count;
        while ((count = await source.ReadAsync(buffer, token)) > 0)
        {
            if (destination.Length + count > limit) throw new InvalidDataException("Preview output exceeded limit.");
            await destination.WriteAsync(buffer.AsMemory(0, count), token);
        }
    }

    private static async Task DrainBoundedAsync(StreamReader reader, int limit, CancellationToken token)
    {
        var buffer = new char[4096];
        var total = 0;
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            if (count > limit - total) throw new InvalidDataException("Preview error output exceeded limit.");
            total += count;
        }
    }
}
