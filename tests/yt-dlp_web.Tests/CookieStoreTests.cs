using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class CookieStoreTests : IDisposable
{
    internal const string Header = "# Netscape HTTP Cookie File\n";
    internal const string Allowed = ".youtube.com\tTRUE\t/\tTRUE\t0\tSID\tsynthetic-secret\n";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
    private readonly EphemeralDataProtectionProvider _keys = new();
    private readonly TestClock _clock = new();

    private CookieStore Store(int capacity = 50) =>
        new(_root.FullName, _keys, Options.Create(new YtDlpOptions { MaxCookieBrowsers = capacity }), _clock);

    internal static async Task<CookieUploadResult> Upload(ICookieStore store, string browser, string text)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return await store.SaveAsync(browser, stream);
    }

    [Fact]
    public async Task FiltersDomainsAndReportsEarliestExpiry()
    {
        var store = Store();
        var result = await Upload(store, "one", Header + Allowed +
            "#HttpOnly_.accounts.google.com\tTRUE\t/\tTRUE\t1900000000.5\tA\tv\n" +
            "m.youtube.com\tFALSE\t/\tTRUE\t2000000000\tB\tv\n" +
            "google.com\tFALSE\t/\tTRUE\t\tC\tv\n" +
            ".notyoutube.com\tTRUE\t/\tTRUE\t1\tD\tv\n" +
            ".youtube.com.example.com\tTRUE\t/\tTRUE\t1\tE\tv\n");

        Assert.Equal(new CookieUploadResult(4, 2, DateTimeOffset.FromUnixTimeSeconds(1900000000).AddMilliseconds(500)), result);
        using var checkout = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("one"));
        var text = File.ReadAllText(checkout.Path);
        Assert.Contains("#HttpOnly_.accounts.google.com", text);
        Assert.DoesNotContain("notyoutube", text);
        Assert.DoesNotContain("example.com", text);
    }

    [Theory]
    [InlineData("{\"cookies\":[]}")]
    [InlineData(Header + "not a cookie")]
    [InlineData(Header + ".youtube.com\tFALSE\t/\tTRUE\t0\tSID\tv")]
    [InlineData(Header + ".youtube.com\tTRUE\t/\tTRUE\t-1\tSID\tv")]
    [InlineData(Header + ".example.com\tTRUE\t/\tTRUE\t0\tSID\tv")]
    public async Task InvalidUploadDoesNotReplaceExistingCookies(string text)
    {
        var store = Store();
        Assert.Null((await Upload(store, "one", Header + Allowed)).Error);
        Assert.NotNull((await Upload(store, "one", text)).Error);
        Assert.Equal(1, store.GetStatus("one")?.Count);
    }

    [Fact]
    public async Task AcceptsExactlyOneMiBAndRejectsTheNextByte()
    {
        var store = Store();
        var start = Header + Allowed + "#";
        var limit = start + new string('x', CookieStore.MaxUploadBytes - start.Length);
        Assert.Null((await Upload(store, "one", limit)).Error);
        Assert.NotNull((await Upload(store, "two", limit + "x")).Error);
        Assert.Null(store.GetStatus("two"));
    }

    [Fact]
    public async Task EncryptsAndRefreshesWithoutLeakingAcrossBrowsersOrKeys()
    {
        var store = Store();
        await Upload(store, "one", Header + Allowed);
        var file = Assert.Single(_root.GetFiles("*.bin"));
        Assert.Matches("^[a-f0-9]{64}\\.bin$", file.Name);
        Assert.DoesNotContain("synthetic-secret", Encoding.UTF8.GetString(File.ReadAllBytes(file.FullName)));
        Assert.Null(await store.CheckoutAsync("two"));
        var newKeys = new CookieStore(_root.FullName, new EphemeralDataProtectionProvider(),
            Options.Create(new YtDlpOptions()), _clock);
        Assert.Null(newKeys.GetStatus("one"));
        Assert.Null(await newKeys.CheckoutAsync("one"));

        var restarted = Store();
        var status = Assert.IsType<CookieStatus>(restarted.GetStatus("one"));
        var checkout = Assert.IsType<CookieCheckout>(await restarted.CheckoutAsync("one"));
        Assert.Contains("synthetic-secret", File.ReadAllText(checkout.Path));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(checkout.Path));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(Path.GetDirectoryName(checkout.Path)!));
        }

        File.WriteAllText(checkout.Path, Header + Allowed.Replace("synthetic-secret", "refreshed-value") +
            ".example.net\tTRUE\t/\tTRUE\t0\tOther\tv\n");
        checkout.Dispose();
        Assert.False(File.Exists(checkout.Path));
        Assert.False(Directory.Exists(Path.GetDirectoryName(checkout.Path)));
        Assert.Equal(status.UploadedAt, restarted.GetStatus("one")?.UploadedAt);
        using var refreshed = Assert.IsType<CookieCheckout>(await restarted.CheckoutAsync("one"));
        Assert.Equal(Header + Allowed.Replace("synthetic-secret", "refreshed-value"), File.ReadAllText(refreshed.Path));
    }

    [Fact]
    public async Task StaleRunCannotOverwriteReplacementOrUndoDeletion()
    {
        var store = Store();
        await Upload(store, "one", Header + Allowed);
        var checkout = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("one"));
        File.WriteAllText(checkout.Path, Header + Allowed.Replace("synthetic-secret", "stale"));
        await Upload(store, "one", Header + Allowed.Replace("synthetic-secret", "replacement"));
        checkout.Dispose();
        using var replaced = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("one"));
        Assert.Contains("replacement", File.ReadAllText(replaced.Path));
        File.WriteAllText(replaced.Path, Header + Allowed);
        var deleted = store.DeleteAsync("one");
        await WaitForRevocation(replaced);
        Assert.False(deleted.IsCompleted);
        replaced.Dispose();
        Assert.True(await deleted.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Null(store.GetStatus("one"));
        Assert.False(File.Exists(replaced.Path));
    }

    [Fact]
    public async Task SerializesOneBrowserAndReloadsThePreviousRunsChanges()
    {
        var store = Store();
        await Upload(store, "one", Header + Allowed);
        await Upload(store, "two", Header + Allowed);
        using var first = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("one"));
        using var otherBrowser = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("two"));
        using var cancelled = new CancellationTokenSource();
        var waiting = store.CheckoutAsync("one", cancelled.Token);
        Assert.False(waiting.IsCompleted);
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);

        var secondTask = store.CheckoutAsync("one");
        Assert.False(secondTask.IsCompleted);
        File.WriteAllText(first.Path, Header + Allowed.Replace("synthetic-secret", "first-refresh"));
        first.Dispose();
        using var second = Assert.IsType<CookieCheckout>(await secondTask.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Contains("first-refresh", File.ReadAllText(second.Path));
    }

    [Fact]
    public async Task StartupAndSweepReclaimOrphansAndKeepActiveJars()
    {
        var store = Store();
        await Upload(store, "one", Header + Allowed);
        using var checkout = Assert.IsType<CookieCheckout>(await store.CheckoutAsync("one"));
        var tempRoot = Directory.GetParent(Path.GetDirectoryName(checkout.Path)!)!;
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                File.GetUnixFileMode(tempRoot.FullName));
        var orphan = tempRoot.CreateSubdirectory(new string('a', 64));
        var orphanFile = Path.Combine(orphan.FullName, "cookies.txt");
        File.WriteAllText(orphanFile, Header + Allowed);

        using var service = new CookieSweepService(store, NullLogger<CookieSweepService>.Instance);
        await service.StartAsync(CancellationToken.None);
        Assert.False(File.Exists(orphanFile));
        Assert.True(File.Exists(checkout.Path));
        await service.StopAsync(CancellationToken.None);

        var jarDirectory = Path.GetDirectoryName(checkout.Path)!;
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(jarDirectory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                checkout.Dispose();
                if (File.Exists(checkout.Path))
                {
                    store.Sweep();
                    Assert.True(File.Exists(checkout.Path));
                }
            }
            finally
            {
                if (Directory.Exists(jarDirectory))
                    File.SetUnixFileMode(jarDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }
        else
        {
            using var locked = File.Open(checkout.Path, FileMode.Open, FileAccess.Read, FileShare.None);
            checkout.Dispose();
            store.Sweep();
            Assert.True(File.Exists(checkout.Path));
        }

        // Root can delete mode-0500 jars. Simulate the leftover when no OS denial occurred.
        if (!File.Exists(checkout.Path))
        {
            Directory.CreateDirectory(jarDirectory);
            File.WriteAllText(checkout.Path, Header + Allowed);
        }
        store.Sweep();
        Assert.False(File.Exists(checkout.Path));
    }

    [Fact]
    public async Task StartupReclaimsLegacyJarDirectories()
    {
        var directory = Directory.CreateTempSubdirectory("unpublished-cookie-fixture-");
        var legacy = Path.Combine(Path.GetTempPath(), "ytdlp-cookies-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "cookies.txt"), Header + Allowed);
            directory.MoveTo(legacy);
            await Sweep(Store());
            Assert.False(Directory.Exists(legacy));
        }
        finally
        {
            if (Directory.Exists(directory.FullName))
                Directory.Delete(directory.FullName, recursive: true);
        }
    }

    private static Task WaitForRevocation(CookieCheckout checkout) =>
        Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Task.Delay(Timeout.Infinite, checkout.Revoked).WaitAsync(TimeSpan.FromSeconds(5)));

    [Fact]
    public async Task SweepUsesIdleTimeAndProtectsActiveDownload()
    {
        var store = Store();
        await Upload(store, "idle", Header + Allowed);
        await Upload(store, "browsing", Header + Allowed);
        await Upload(store, "running", Header + Allowed);
        var activity = Assert.IsAssignableFrom<IDisposable>(store.BeginDownload("running"));
        _clock.Advance(TimeSpan.FromHours(23));
        store.Touch("browsing");
        _clock.Advance(TimeSpan.FromHours(2));
        store.Touch("idle");
        await Sweep(store);
        Assert.Null(store.GetStatus("idle"));
        Assert.NotNull(store.GetStatus("browsing"));
        Assert.NotNull(store.GetStatus("running"));
        Assert.Equal(2, _root.GetFiles().Length);
        activity.Dispose();
        _clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));
        await Sweep(store);
        Assert.Empty(_root.GetFiles());
    }

    [Fact]
    public async Task KeepsFiftyAndEvictsOldestIdle()
    {
        var store = Store();
        for (int i = 0; i < 51; i++)
        {
            Assert.Null((await Upload(store, $"browser-{i}", Header + Allowed)).Error);
            _clock.Advance(TimeSpan.FromSeconds(1));
        }
        Assert.Equal(50, _root.GetFiles().Length);
        Assert.Null(store.GetStatus("browser-0"));
        Assert.NotNull(store.GetStatus("browser-1"));
        Assert.NotNull(store.GetStatus("browser-50"));

        var smaller = Store(capacity: 2);
        using var active = smaller.BeginDownload("browser-1");
        await Sweep(smaller);
        Assert.Equal(2, _root.GetFiles().Length);
        Assert.NotNull(smaller.GetStatus("browser-1"));
        Assert.Null(smaller.GetStatus("browser-49"));
        Assert.NotNull(smaller.GetStatus("browser-50"));
    }

    private static async Task Sweep(CookieStore store)
    {
        using var service = new CookieSweepService(store, NullLogger<CookieSweepService>.Instance);
        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan time) => _now += time;
    }
}
