using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public record MediaPreview(string? Title, string? Channel, double? Duration, string? Thumbnail, bool IsLive, IReadOnlyList<int> Heights, int? MaxHeight);
public interface IMediaPreviewService { Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default); }

public sealed class MediaPreviewService(IOptions<YtDlpOptions> options, ICookieStore cookies) : IMediaPreviewService
{
    private readonly SemaphoreSlim _slots = new(3);
    private readonly Dictionary<(string Url, bool Cookies), (DateTimeOffset At, MediaPreview Value)> _cache = new();
    private readonly object _gate = new();

    public async Task<MediaPreview?> GetAsync(string url, bool useCookies, string? browserId, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
        var yt = CookieStore.IsDomain(uri.IdnHost.TrimEnd('.'), "youtube.com") || uri.IdnHost.Equals("youtu.be", StringComparison.OrdinalIgnoreCase);
        useCookies &= yt && browserId is not null;
        var key = (uri.AbsoluteUri, useCookies);
        lock (_gate) if (_cache.TryGetValue(key, out var item) && DateTimeOffset.UtcNow - item.At < TimeSpan.FromMinutes(10)) return item.Value;
        await _slots.WaitAsync(cancellationToken);
        try
        {
            using var checkout = useCookies ? await cookies.CheckoutAsync(browserId!, cancellationToken).WaitAsync(TimeSpan.FromMilliseconds(100), cancellationToken).ContinueWith(t => t.Status == TaskStatus.RanToCompletion ? t.Result : null, cancellationToken) : null;
            using var linked = checkout is null ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, checkout.Revoked);
            linked.CancelAfter(TimeSpan.FromSeconds(30));
            if (checkout is not null && uri.Scheme == "http") uri = new UriBuilder(uri) { Scheme = "https", Port = -1 }.Uri;
            var deno = options.Value.DenoPath;
            var psi = new ProcessStartInfo { FileName = options.Value.ResolveExecutablePath(), UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var arg in YtDlpArguments.BuildPreview(uri, !string.IsNullOrWhiteSpace(deno) && File.Exists(deno) ? deno : null, checkout?.Path)) psi.ArgumentList.Add(arg);
            if (!string.IsNullOrWhiteSpace(deno) && Path.GetDirectoryName(deno) is { Length: > 0 } dir) psi.Environment["PATH"] = dir + Path.PathSeparator + (Environment.GetEnvironmentVariable("PATH") ?? "");
            using var process = Process.Start(psi);
            if (process is null) return null;
            using var output = new MemoryStream();
            var drainError = process.StandardError.ReadToEndAsync(linked.Token);
            var read = Task.Run(async () => { var buffer = new byte[8192]; int n; while ((n = await process.StandardOutput.BaseStream.ReadAsync(buffer, linked.Token)) > 0) { if (output.Length + n > 20 * 1024 * 1024) throw new InvalidDataException(); await output.WriteAsync(buffer.AsMemory(0, n), linked.Token); } }, linked.Token);
            try { await process.WaitForExitAsync(linked.Token); await Task.WhenAll(read, drainError); }
            catch { try { process.Kill(true); } catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { } throw; }
            if (process.ExitCode != 0) return null;
            using var json = JsonDocument.Parse(output.ToArray()); var root = json.RootElement;
            var heights = root.TryGetProperty("formats", out var formats) ? formats.EnumerateArray().Where(f => f.TryGetProperty("vcodec", out var codec) && codec.GetString() != "none" && f.TryGetProperty("height", out _)).Select(f => f.GetProperty("height").GetInt32()).Distinct().Order().ToArray() : [];
            var thumb = root.TryGetProperty("thumbnail", out var t) ? t.GetString() : null;
            if (!Uri.TryCreate(thumb, UriKind.Absolute, out var tu) || tu.Scheme is not ("http" or "https")) thumb = null;
            var preview = new MediaPreview(GetString("title"), GetString("channel") ?? GetString("uploader"), root.TryGetProperty("duration", out var duration) && duration.ValueKind == JsonValueKind.Number ? duration.GetDouble() : null, thumb, root.TryGetProperty("is_live", out var live) && live.ValueKind == JsonValueKind.True, heights, heights.Length == 0 ? null : heights.Max());
            lock (_gate) { if (_cache.Count >= 200) _cache.Remove(_cache.Keys.First()); _cache[key] = (DateTimeOffset.UtcNow, preview); }
            return preview;
            string? GetString(string name) => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        finally { _slots.Release(); }
    }
}
