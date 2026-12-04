using System.Globalization;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public record CookieUploadResult(int Kept, int Dropped, DateTimeOffset? EarliestExpiry, string? Error = null);
public record CookieStatus(DateTimeOffset UploadedAt, int Count, DateTimeOffset? EarliestExpiry, DateTimeOffset IdleExpiresAt);

public interface ICookieStore
{
    Task<CookieUploadResult> SaveAsync(string browserId, Stream upload, CancellationToken cancellationToken = default);
    CookieStatus? GetStatus(string browserId);
    bool Delete(string browserId);
    void Touch(string browserId);
    IDisposable? BeginDownload(string browserId);
    CookieCheckout? Checkout(string browserId);
}

public sealed class CookieCheckout : IDisposable
{
    private Action? _checkIn;
    public string Path { get; }

    internal CookieCheckout(string path, Action checkIn)
    {
        Path = path;
        _checkIn = checkIn;
    }

    public void Dispose() => Interlocked.Exchange(ref _checkIn, null)?.Invoke();
}

public sealed class CookieStore : ICookieStore
{
    public const int MaxUploadBytes = 1024 * 1024;
    private const string Header = "# Netscape HTTP Cookie File";
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly object _gate = new();
    private readonly Dictionary<string, int> _active = new();
    private readonly string _root;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _clock;
    private readonly TimeSpan _idle;
    private readonly int _capacity;

    public CookieStore(string root, IDataProtectionProvider protection, IOptions<YtDlpOptions> options, TimeProvider clock)
    {
        _root = root;
        _protector = protection.CreateProtector("yt-dlp_web.Cookies.v1");
        _clock = clock;
        _idle = TimeSpan.FromHours(Math.Max(1, options.Value.CookieIdleHours));
        _capacity = Math.Max(1, options.Value.MaxCookieBrowsers);
        Directory.CreateDirectory(_root);
    }

    public async Task<CookieUploadResult> SaveAsync(string browserId, Stream upload, CancellationToken cancellationToken = default)
    {
        CookieData? data;
        int dropped;
        try
        {
            (data, dropped) = await ReadCookiesAsync(upload, _clock.GetUtcNow(), cancellationToken);
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            return new(0, 0, null, "Could not read the cookies upload.");
        }

        if (data == null)
            return new(0, 0, null, "Upload a valid Netscape cookies.txt file of at most 1 MB.");
        if (data.Count == 0)
            return new(0, dropped, null, "No YouTube or Google cookies were found.");

        var path = EntryPath(browserId);
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                Sweep();
                var entries = Entries();
                bool needsSpace = !File.Exists(path) && entries.Length >= _capacity;
                var oldest = needsSpace ? entries.FirstOrDefault(entry => !_active.ContainsKey(entry.FullName)) : null;
                if (needsSpace && oldest == null)
                    return new(0, dropped, null, "Cookie storage is full while other browsers are downloading.");

                WriteEntry(path, data);
                try
                {
                    oldest?.Delete();
                }
                catch
                {
                    File.Delete(path);
                    throw;
                }
                return new(data.Count, dropped, data.EarliestExpiry);
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                return new(0, dropped, null, "Could not save cookies.");
            }
        }
    }

    public CookieStatus? GetStatus(string browserId)
    {
        var path = EntryPath(browserId);
        lock (_gate)
        {
            if (ReadEntry(path) is not { } entry)
                return null;

            var lastActivity = _active.ContainsKey(path) ? _clock.GetUtcNow() : File.GetLastWriteTimeUtc(path);
            return new(entry.Data.UploadedAt, entry.Data.Count, entry.Data.EarliestExpiry, lastActivity + _idle);
        }
    }

    public bool Delete(string browserId)
    {
        var path = EntryPath(browserId);
        lock (_gate)
        {
            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                return false;
            }
        }
    }

    public void Touch(string browserId)
    {
        lock (_gate)
        {
            TouchEntry(EntryPath(browserId));
        }
    }

    public IDisposable? BeginDownload(string browserId)
    {
        var path = EntryPath(browserId);
        lock (_gate)
        {
            if (!TouchEntry(path))
                return null;

            Pin(path);
            return new Activity(() => EndDownload(path));
        }
    }

    public CookieCheckout? Checkout(string browserId)
    {
        var path = EntryPath(browserId);
        lock (_gate)
        {
            if (ReadEntry(path) is not { } entry)
                return null;

            DirectoryInfo? directory = null;
            try
            {
                directory = CreatePrivateDirectory();
                var temp = Path.Combine(directory.FullName, "cookies.txt");
                var fileOptions = new FileStreamOptions
                {
                    Mode = FileMode.CreateNew,
                    Access = FileAccess.Write
                };
                if (!OperatingSystem.IsWindows())
                    fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                using (var stream = new FileStream(temp, fileOptions))
                using (var writer = new StreamWriter(stream, Utf8))
                {
                    writer.Write(entry.Data.Text);
                }

                Pin(path);
                return new CookieCheckout(temp, () => CheckIn(path, entry, temp, directory));
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                directory?.Delete(recursive: true);
                return null;
            }
        }
    }

    internal void Sweep()
    {
        lock (_gate)
        {
            var entries = Entries();
            int remaining = entries.Length;
            foreach (var entry in entries)
            {
                if (_active.ContainsKey(entry.FullName))
                    continue;
                if (entry.LastWriteTimeUtc + _idle >= _clock.GetUtcNow() && remaining <= _capacity)
                    break;
                entry.Delete();
                remaining--;
            }
        }
    }

    private void CheckIn(string path, (CookieData Data, byte[] Ciphertext) original, string temp, DirectoryInfo directory)
    {
        try
        {
            using var stream = File.OpenRead(temp);
            var (data, _) = ReadCookiesAsync(stream, original.Data.UploadedAt, CancellationToken.None).GetAwaiter().GetResult();
            if (data == null || data == original.Data)
                return;

            lock (_gate)
            {
                // A replacement upload, deletion, or newer check-in wins over this run.
                if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(original.Ciphertext))
                    return;

                if (data.Count == 0)
                    File.Delete(path);
                else
                    WriteEntry(path, data);
            }
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            // A lost or malformed export leaves the encrypted upload intact.
        }
        finally
        {
            try
            {
                directory.Delete(recursive: true);
            }
            finally
            {
                EndDownload(path);
            }
        }
    }

    private static DirectoryInfo CreatePrivateDirectory()
    {
        if (!OperatingSystem.IsWindows())
            return Directory.CreateTempSubdirectory("ytdlp-cookies-");

        using var identity = WindowsIdentity.GetCurrent();
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        var directory = new DirectoryInfo(Path.Combine(Path.GetTempPath(), $"ytdlp-cookies-{Guid.NewGuid():N}"));
        directory.Create(security);
        return directory;
    }

    private bool TouchEntry(string path)
    {
        try
        {
            if (!IsCurrent(path))
                return false;
            File.SetLastWriteTimeUtc(path, _clock.GetUtcNow().UtcDateTime);
            return true;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            return false;
        }
    }

    private bool IsCurrent(string path) => File.Exists(path)
        && (_active.ContainsKey(path) || File.GetLastWriteTimeUtc(path) + _idle >= _clock.GetUtcNow());

    private void Pin(string path) => _active[path] = _active.GetValueOrDefault(path) + 1;

    private void EndDownload(string path)
    {
        lock (_gate)
        {
            TouchEntry(path);
            if (_active[path] == 1)
                _active.Remove(path);
            else
                _active[path]--;
        }
    }

    private string EntryPath(string browserId) =>
        Path.Combine(_root, Convert.ToHexString(SHA256.HashData(Utf8.GetBytes(browserId))).ToLowerInvariant() + ".bin");

    private FileInfo[] Entries() => new DirectoryInfo(_root).GetFiles("*.bin")
        .OrderBy(file => file.LastWriteTimeUtc).ThenBy(file => file.Name, StringComparer.Ordinal).ToArray();

    private (CookieData Data, byte[] Ciphertext)? ReadEntry(string path)
    {
        try
        {
            if (!IsCurrent(path))
                return null;

            var payload = File.ReadAllBytes(path);
            var data = JsonSerializer.Deserialize<CookieData>(_protector.CreateProtector(Path.GetFileName(path)).Unprotect(payload));
            return data == null ? null : (data, payload);
        }
        catch (Exception ex) when (IsStorageError(ex) || ex is JsonException)
        {
            return null;
        }
    }

    private void WriteEntry(string path, CookieData data)
    {
        var temp = Path.Combine(_root, $"{Guid.NewGuid():N}.tmp");
        try
        {
            var payload = _protector.CreateProtector(Path.GetFileName(path)).Protect(JsonSerializer.SerializeToUtf8Bytes(data));
            File.WriteAllBytes(temp, payload);
            File.SetLastWriteTimeUtc(temp, _clock.GetUtcNow().UtcDateTime);
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    private static bool IsStorageError(Exception ex) => ex is IOException or UnauthorizedAccessException or CryptographicException;

    private static async Task<(CookieData? Data, int Dropped)> ReadCookiesAsync(
        Stream stream, DateTimeOffset uploadedAt, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            int read = await stream.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, MaxUploadBytes + 1 - buffer.Length)),
                cancellationToken).ConfigureAwait(false);
            if (read == 0)
                break;
            if (buffer.Length + read > MaxUploadBytes)
                return (null, 0);
            buffer.Write(chunk, 0, read);
        }

        string text;
        try
        {
            text = Utf8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return (null, 0);
        }

        using var lines = new StringReader(text);
        if (lines.ReadLine() is not (Header or "# HTTP Cookie File"))
            return (null, 0);

        var kept = new StringBuilder(Header).Append('\n');
        int count = 0, dropped = 0;
        DateTimeOffset? earliest = null;
        while (lines.ReadLine() is { } line)
        {
            const string httpOnly = "#HttpOnly_";
            bool isHttpOnly = line.StartsWith(httpOnly, StringComparison.Ordinal);
            if (string.IsNullOrWhiteSpace(line) || (!isHttpOnly && line.StartsWith('#')))
                continue;

            var fields = line.Split('\t');
            var rawDomain = isHttpOnly ? fields[0][httpOnly.Length..] : fields[0];
            var domain = rawDomain.StartsWith('.') ? rawDomain[1..] : rawDomain;
            if (fields.Length != 7 || Uri.CheckHostName(domain) != UriHostNameType.Dns ||
                fields[1] != (rawDomain.StartsWith('.') ? "TRUE" : "FALSE") ||
                !fields[2].StartsWith('/') || fields[3] is not ("TRUE" or "FALSE") ||
                !TryParseExpiry(fields[4], out var expiry) ||
                (fields[5].Length == 0 && fields[6].Length == 0) ||
                fields.Any(field => field.Any(char.IsControl)))
                return (null, 0);

            if (!IsDomain(domain, "youtube.com") && !IsDomain(domain, "google.com"))
            {
                dropped++;
                continue;
            }

            if (expiry != null && (earliest == null || expiry < earliest))
                earliest = expiry;
            kept.Append(line).Append('\n');
            count++;
        }

        return (new CookieData(kept.ToString(), uploadedAt, count, earliest), dropped);
    }

    private static bool TryParseExpiry(string field, out DateTimeOffset? expiry)
    {
        expiry = null;
        if (field.Length == 0)
            return true;
        if (!decimal.TryParse(field, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds) ||
            seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            return false;
        if (seconds > 0)
            expiry = DateTimeOffset.UnixEpoch.AddTicks((long)(seconds * TimeSpan.TicksPerSecond));
        return true;
    }

    internal static bool IsDomain(string host, string domain) =>
        host.Equals(domain, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

    private sealed record CookieData(string Text, DateTimeOffset UploadedAt, int Count, DateTimeOffset? EarliestExpiry);

    private sealed class Activity(Action end) : IDisposable
    {
        private Action? _end = end;
        public void Dispose() => Interlocked.Exchange(ref _end, null)?.Invoke();
    }
}
