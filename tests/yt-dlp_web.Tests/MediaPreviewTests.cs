using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class MediaPreviewTests
{
    [UnixProcessFact]
    public async Task Service_BlocksPrivateNetworkUrlsByDefaultAndAllowsConfiguredOverride()
    {
        var executable = Path.Combine(Path.GetTempPath(), "yt-dlp-preview-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            await File.WriteAllTextAsync(executable, "#!/bin/sh\nprintf '{\"title\":\"allowed\"}'\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var cookies = new NoopCookieStore();
            var blocked = new MediaPreviewService(Options.Create(new YtDlpOptions { ExecutablePath = executable }), cookies, NullLogger<MediaPreviewService>.Instance);
            Assert.Null(await blocked.GetAsync("http://127.0.0.1/", false, null));
            var allowed = new MediaPreviewService(Options.Create(new YtDlpOptions { AllowPrivateNetworkUrls = true, ExecutablePath = executable }), cookies, NullLogger<MediaPreviewService>.Instance);
            Assert.Equal("allowed", (await allowed.GetAsync("http://127.0.0.1/", false, null))?.Title);

            await File.WriteAllTextAsync(executable, "#!/bin/sh\nprintf '{\"title\":\"ignored\"}'\nhead -c 65537 /dev/zero | tr '\\000' x >&2\n");
            var noisy = new MediaPreviewService(Options.Create(new YtDlpOptions { ExecutablePath = executable }), cookies, NullLogger<MediaPreviewService>.Instance);
            Assert.Null(await noisy.GetAsync("https://example.com/video", false, null));
        }
        finally { File.Delete(executable); }
    }

    [UnixProcessFact]
    public async Task QueuedRequestRechecksCacheAfterSlotAdmission()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "yt-dlp-preview-queued-" + Guid.NewGuid().ToString("N")));
        try
        {
            var executable = Path.Combine(dir.FullName, "fake-yt-dlp");
            var trace = Path.Combine(dir.FullName, "trace");
            var release = Path.Combine(dir.FullName, "release");
            await File.WriteAllTextAsync(executable,
                "#!/bin/sh\nroot=\"$(dirname \"$0\")\"\nprintf 'x\\n' >> \"$root/trace\"\nwhile [ ! -f \"$root/release\" ]; do sleep 0.01; done\nprintf '{\"title\":\"preview-title\"}'\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var service = new MediaPreviewService(
                Options.Create(new YtDlpOptions { ExecutablePath = executable }),
                new NoopCookieStore(), NullLogger<MediaPreviewService>.Instance);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var url = "https://example.com/video";
            var running = Enumerable.Range(0, 3).Select(_ => service.GetAsync(url, false, null, timeout.Token)).ToArray();
            while (!File.Exists(trace) || File.ReadAllLines(trace).Length < 3)
                await Task.Delay(10, timeout.Token);
            // The preview service admits three requests; this fourth waits for a slot.
            var queued = service.GetAsync(url, false, null, timeout.Token);
            Assert.False(queued.IsCompleted);
            File.WriteAllText(release, "");
            var results = await Task.WhenAll([.. running, queued]).WaitAsync(timeout.Token);
            Assert.All(results, result => Assert.Equal("preview-title", result?.Title));
            // The queued request rechecked the cache after admission instead of
            // launching a fourth process for the same key.
            Assert.Equal(3, File.ReadAllLines(trace).Length);
        }
        finally { dir.Delete(recursive: true); }
    }

    private sealed class NoopCookieStore : ICookieStore
    {
        public Task<CookieUploadResult> SaveAsync(string browserId, Stream upload, CancellationToken cancellationToken = default) => Task.FromResult(new CookieUploadResult(0, 0, null));
        public IDisposable? BeginDownload(string browserId) => null;
        public Task<CookieCheckout?> CheckoutAsync(string browserId, CancellationToken cancellationToken = default) => Task.FromResult<CookieCheckout?>(null);
        public CookieStatus? GetStatus(string browserId) => null;
        public Task<bool> DeleteAsync(string browserId) => Task.FromResult(false);
        public void Touch(string browserId) { }
    }
    [Fact]
    public void Cache_ExpiresAndSeparatesCookieBrowsersWithinCapacity()
    {
        var clock = new MutableTimeProvider();
        var cache = new PreviewCache(clock, 2);
        var value = new MediaPreview("title", null, null, null, false, [], null);
        cache.Set("url", "browser-a", value);
        Assert.True(cache.TryGet("url", "browser-a", out var hit));
        Assert.Same(value, hit);
        Assert.False(cache.TryGet("url", "browser-b", out _));
        Assert.False(cache.TryGet("url", null, out _));
        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.False(cache.TryGet("url", "browser-a", out _));
        cache.Set("one", null, value);
        cache.Set("two", null, value);
        cache.Set("three", null, value);
        Assert.False(cache.TryGet("one", null, out _));
        Assert.True(cache.TryGet("three", null, out _));
    }

    private sealed class MutableTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan amount) => _now += amount;
    }

    [Fact]
    public void Parser_UsesValidVideoHeightsAndDropsUnsafeThumbnail()
    {
        const string json = """{"title":"t","channel":"c","duration":123,"thumbnail":"javascript:alert(1)","is_live":true,"formats":[{"vcodec":"avc1","height":720},{"vcodec":"vp9","height":720},{"vcodec":"none","height":1080},{"vcodec":null,"height":2160},{"vcodec":"av1","height":null},{"vcodec":"av1","height":0},{"height":4320}]}""";
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes(json));
        Assert.Equal([720], preview.Heights);
        Assert.Equal(720, preview.MaxHeight);
        Assert.True(preview.IsLive);
        Assert.Null(preview.Thumbnail);
        Assert.Equal("t", preview.Title);
        Assert.Equal(123, preview.Duration);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"formats\"")]
    public void Parser_HandlesMissingFieldsAndNonArrayFormats(string formats)
    {
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes("{\"formats\":" + formats + "}"));
        Assert.Empty(preview.Heights);
        Assert.Null(preview.Title);
        Assert.False(preview.IsLive);
    }

    [Fact]
    public void Parser_AcceptsHttpThumbnail()
    {
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes("{\"thumbnail\":\"https://example.com/t.jpg\"}"));
        Assert.Equal("https://example.com/t.jpg", preview.Thumbnail);
    }

    [Theory]
    [InlineData("2160", 1080, false)]
    [InlineData("1440", 1440, true)]
    [InlineData("1440", 1080, false)]
    [InlineData("1080", 720, false)]
    [InlineData("720", 720, true)]
    [InlineData("best", 240, true)]
    [InlineData("smallest", 240, true)]
    [InlineData("1080", null, true)]
    public void Quality_EnablesAndResolvesOptions(string option, int? max, bool enabled)
    {
        Assert.Equal(enabled, PreviewQuality.IsEnabled(option, max));
        Assert.Equal(enabled ? option : "best", PreviewQuality.Resolve(option, max));
    }
}
