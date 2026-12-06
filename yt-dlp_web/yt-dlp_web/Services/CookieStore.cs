using System.Globalization;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public record CookieUploadResult(int Kept, int Dropped, DateTimeOffset? EarliestExpiry, string? Error = null);
public record CookieStatus(DateTimeOffset UploadedAt, int Count, DateTimeOffset? EarliestExpiry, DateTimeOffset IdleExpiresAt);

public interface ICookieStore
{
    Task<CookieUploadResult> SaveAsync(string browserId, Stream upload, CancellationToken cancellationToken = default);
    CookieStatus? GetStatus(string browserId);
    Task<bool> DeleteAsync(string browserId);
    void Touch(string browserId);
    IDisposable? BeginDownload(string browserId);
    Task<CookieCheckout?> CheckoutAsync(string browserId, CancellationToken cancellationToken = default);
}

public sealed class CookieCheckout : IDisposable
{
    private Action? _checkIn;
    private readonly CancellationTokenSource _revoked = new();
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? _revocation;
    private Task? _exitConfirmation;
    public string Path { get; }
    public CancellationToken Revoked { get; }
    internal Task Drained => _drained.Task;
    internal Task RevokeAsync() => _revocation = _revoked.CancelAsync();
    internal void QuarantineUntil(Task exitConfirmation) => _exitConfirmation = exitConfirmation;

    internal CookieCheckout(string path, Action checkIn)
    {
        Path = path;
        Revoked = _revoked.Token;
        _checkIn = checkIn;
    }

    public void Dispose()
    {
        var checkIn = Interlocked.Exchange(ref _checkIn, null);
        if (checkIn == null)
            return;
        if (_exitConfirmation is { } exit)
        {
            _ = CheckInAfterExitAsync(exit, checkIn);
            return;
        }
        CompleteCheckIn(checkIn);
    }

    private async Task CheckInAfterExitAsync(Task exit, Action checkIn)
    {
        try
        {
            await exit.ConfigureAwait(false);
        }
        catch
        {
            // An unconfirmed exit must never make this checkout reusable.
            return;
        }
        CompleteCheckIn(checkIn);
    }

    private void CompleteCheckIn(Action checkIn)
    {
        try
        {
            checkIn();
        }
        finally
        {
            _drained.SetResult();
            if (_revocation is { IsCompleted: false } cancellation)
                _ = cancellation.ContinueWith(_ => _revoked.Dispose(), CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            else
                _revoked.Dispose();
        }
    }
}

public sealed class CookieStore : ICookieStore
{
    internal static readonly Guid HistoricalKeyId = new("767ccfc1-4ef2-457c-9f85-82fdaf85e914");
    private static readonly TimeSpan DeleteWait = TimeSpan.FromSeconds(4);
    public const int MaxUploadBytes = 1024 * 1024;
    private const string Header = "# Netscape HTTP Cookie File";
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private readonly object _gate = new();
    private readonly Dictionary<string, int> _active = new();
    private readonly Dictionary<string, CookieCheckout> _checkouts = new();
    private readonly Dictionary<string, TaskCompletionSource<bool>> _deleting = new();
    private readonly string _root;
    private readonly DirectoryInfo _tempRoot;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _clock;
    private readonly TimeSpan _idle;
    private readonly int _capacity;

    public CookieStore(string root, IDataProtectionProvider protection, IOptions<YtDlpOptions> options, TimeProvider clock)
    {
        _root = Path.GetFullPath(root);
        _protector = protection.CreateProtector("yt-dlp_web.Cookies.v1");
        _clock = clock;
        _idle = TimeSpan.FromHours(Math.Max(1, options.Value.CookieIdleHours));
        _capacity = Math.Max(1, options.Value.MaxCookieBrowsers);
        Directory.CreateDirectory(_root);
        _tempRoot = CreatePrivateDirectory(Path.Combine(Path.GetTempPath(), "ytdlp-cookie-jars-" + Hash(_root)));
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
            if (_deleting.ContainsKey(path))
                return new(0, dropped, null, "Cookie deletion is still in progress.");
            try
            {
                SweepEntries();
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

    internal static void RevokeHistoricalKey(IKeyManager manager, ILogger logger)
    {
        if (!manager.GetAllKeys().Any(key => key.KeyId == HistoricalKeyId && !key.IsRevoked))
            return;

        manager.RevokeKey(HistoricalKeyId, "Previously committed to source control.");
        logger.LogWarning("Revoked a previously exposed Data Protection key.");
    }

    public async Task<bool> DeleteAsync(string browserId)
    {
        try
        {
            return await StartDeletion(EntryPath(browserId)).WaitAsync(DeleteWait).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private Task<bool> StartDeletion(string path)
    {
        lock (_gate)
        {
            if (_deleting.TryGetValue(path, out var pending))
                return pending.Task;

            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                return Task.FromResult(false);
            }

            if (!_checkouts.TryGetValue(path, out var active))
                return Task.FromResult(RemoveJarDirectory(JarDirectory(path)));

            var deletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _deleting.Add(path, deletion);
            _ = FinishDeletionAsync(path, deletion, active, active.RevokeAsync());
            return deletion.Task;
        }
    }

    private async Task FinishDeletionAsync(string path, TaskCompletionSource<bool> deletion, CookieCheckout active, Task revocation)
    {
        bool removed = false;
        try
        {
            try
            {
                await revocation.ConfigureAwait(false);
            }
            catch (AggregateException)
            {
                // Still wait for check-in if a cancellation callback fails.
            }
            finally
            {
                await active.Drained.ConfigureAwait(false);
            }
            removed = RemoveJarDirectory(JarDirectory(path));
        }
        finally
        {
            lock (_gate)
            {
                _deleting.Remove(path);
                deletion.SetResult(removed);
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

    public async Task<CookieCheckout?> CheckoutAsync(string browserId, CancellationToken cancellationToken = default)
    {
        var path = EntryPath(browserId);
        while (true)
        {
            CookieCheckout active;
            lock (_gate)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_deleting.ContainsKey(path))
                    return null;

                if (!_checkouts.TryGetValue(path, out active!))
                    return OpenJar(path);
            }

            await active.Drained.WaitAsync(cancellationToken).ConfigureAwait(false);
            if (active.Revoked.IsCancellationRequested)
                return null;
        }
    }

    private CookieCheckout? OpenJar(string path)
    {
        if (ReadEntry(path) is not { } entry)
            return null;

        var directory = JarDirectory(path);
        if (!RemoveJarDirectory(directory))
            return null;
        try
        {
            CreatePrivateDirectory(directory.FullName);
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

            var checkout = new CookieCheckout(temp, () => CheckIn(path, entry, temp, directory));
            _checkouts.Add(path, checkout);
            Pin(path);
            return checkout;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            RemoveJarDirectory(directory);
            return null;
        }
    }

    internal bool Sweep()
    {
        lock (_gate)
        {
            bool complete = SweepLegacyJars();
            foreach (var directory in _tempRoot.EnumerateDirectories())
                if (directory.Name.Length == 64 && directory.Name.All(Uri.IsHexDigit) &&
                    !_checkouts.ContainsKey(Path.Combine(_root, directory.Name + ".bin")))
                    complete &= RemoveJarDirectory(directory);

            SweepEntries();
            return complete;
        }
    }

    private static bool SweepLegacyJars()
    {
        bool complete = true;
        foreach (var directory in new DirectoryInfo(Path.GetTempPath()).EnumerateDirectories("ytdlp-cookies-*"))
        {
            try
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    continue;
                if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(directory.FullName) != OwnerDirectory)
                    continue;

                var jar = new FileInfo(Path.Combine(directory.FullName, "cookies.txt"));
                if (jar.Exists && (jar.Attributes & FileAttributes.ReparsePoint) == 0)
                    jar.Delete();
                if (!directory.EnumerateFileSystemInfos().Any())
                    directory.Delete();
            }
            catch (DirectoryNotFoundException)
            {
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                complete = false;
            }
        }
        return complete;
    }

    private void SweepEntries()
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

    private void CheckIn(string path, (CookieData Data, byte[] Ciphertext) original, string temp, DirectoryInfo directory)
    {
        try
        {
            using var stream = File.OpenRead(temp);
            var (data, _) = ReadCookiesSync(stream, original.Data.UploadedAt);
            if (data == null || data == original.Data)
                return;

            lock (_gate)
            {
                // A replacement upload or deletion wins over this run.
                if (_deleting.ContainsKey(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(original.Ciphertext))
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
            lock (_gate)
            {
                RemoveJarDirectory(directory);
                EndDownload(path);
                _checkouts.Remove(path);
            }
        }
    }

    private static readonly UnixFileMode OwnerDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private static DirectoryInfo CreatePrivateDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (directory.LinkTarget != null)
            throw new IOException("Cookie temp directory cannot be a link.");

        if (!OperatingSystem.IsWindows())
        {
            directory = Directory.CreateDirectory(path, OwnerDirectory);
            if (directory.LinkTarget != null || File.GetUnixFileMode(path) != OwnerDirectory)
                throw new IOException("Cookie temp directory must be owner-only.");
            return directory;
        }

        using var identity = WindowsIdentity.GetCurrent();
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        if (directory.Exists)
            directory.SetAccessControl(security);
        else
            directory.Create(security);
        return directory;
    }

    private DirectoryInfo JarDirectory(string path) => new(Path.Combine(_tempRoot.FullName, Path.GetFileNameWithoutExtension(path)));

    private static bool RemoveJarDirectory(DirectoryInfo directory)
    {
        try
        {
            directory.Delete(recursive: true);
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            // Keep it in the dedicated root so the next sweep can retry.
            return false;
        }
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
        Path.Combine(_root, Hash(browserId) + ".bin");

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Utf8.GetBytes(value))).ToLowerInvariant();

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

        return ParseCookies(buffer.GetBuffer(), (int)buffer.Length, uploadedAt);
    }

    private static (CookieData? Data, int Dropped) ReadCookiesSync(Stream stream, DateTimeOffset uploadedAt)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = stream.Read(chunk, 0, (int)Math.Min(chunk.Length, MaxUploadBytes + 1 - buffer.Length))) > 0)
        {
            if (buffer.Length + read > MaxUploadBytes) return (null, 0);
            buffer.Write(chunk, 0, read);
        }
        return ParseCookies(buffer.GetBuffer(), (int)buffer.Length, uploadedAt);
    }

    private static (CookieData? Data, int Dropped) ParseCookies(byte[] bytes, int length, DateTimeOffset uploadedAt)
    {
        string text;
        try
        {
            text = Utf8.GetString(bytes, 0, length).TrimStart('\uFEFF');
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
