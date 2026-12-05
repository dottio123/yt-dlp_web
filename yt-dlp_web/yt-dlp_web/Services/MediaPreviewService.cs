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

public interface IMediaPreviewService
{
    Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default);
}

public sealed class MediaPreviewService : IMediaPreviewService
{
    private readonly IOptions<YtDlpOptions> _options;
    private readonly ICookieStore _cookies;
    private readonly ILogger<MediaPreviewService> _logger;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _slots = new(3);
    private readonly Dictionary<(string Url, string? BrowserId), (DateTimeOffset At, MediaPreview Value)> _cache = new();
    private readonly object _gate = new();

    public MediaPreviewService(IOptions<YtDlpOptions> options, ICookieStore cookies, ILogger<MediaPreviewService> logger, TimeProvider? timeProvider = null)
    { _options = options; _cookies = cookies; _logger = logger; _time = timeProvider ?? TimeProvider.System; }

    public async Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
        var yt = CookieStore.IsDomain(uri.IdnHost.TrimEnd('.'), "youtube.com") || uri.IdnHost.Equals("youtu.be", StringComparison.OrdinalIgnoreCase);
        var cookieBrowser = useCookies && yt ? browserId : null;
        var key = (uri.AbsoluteUri, cookieBrowser);
        lock (_gate)
        {
            if (_cache.TryGetValue(key, out var cached) && _time.GetUtcNow() - cached.At < TimeSpan.FromMinutes(10)) return cached.Value;
        }
        await _slots.WaitAsync(cancellationToken);
        try
        {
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
                try { await Task.WhenAll(stdout, stderr, exit); }
                catch
                {
                    try { process.Kill(true); } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
                    throw;
                }
                if (process.ExitCode != 0) return null;
                var result = MediaPreviewParser.Parse(output.ToArray());
                lock (_gate)
                {
                    if (_cache.Count >= 200) _cache.Remove(_cache.Keys.First());
                    _cache[key] = (_time.GetUtcNow(), result);
                }
                return result;
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or InvalidDataException or JsonException or Win32Exception or InvalidOperationException)
        {
            _logger.LogWarning("Media preview failed ({FailureType}).", ex.GetType().Name);
            return null;
        }
        finally { _slots.Release(); }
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
            total += count;
            if (total > limit) throw new InvalidDataException("Preview diagnostics exceeded limit.");
        }
    }
}
