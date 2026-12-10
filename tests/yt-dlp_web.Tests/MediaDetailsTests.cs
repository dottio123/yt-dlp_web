namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class MediaDetailsFormatterTests
{
    [Fact]
    public void Format_Video_ReturnsLengthResolutionContainerCodecs()
    {
        var json = """
            {
              "format": { "duration": "3661.5" },
              "streams": [
                { "codec_type": "video", "codec_name": "h264", "width": 1920, "height": 1080 },
                { "codec_type": "audio", "codec_name": "aac" }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("1:01:01 · 1080p · MP4 · H.264/AAC", MediaDetailsFormatter.Format(details, "video.mp4"));
    }

    [Fact]
    public void Format_AudioOnly_ReturnsLengthContainerCodecBitrate()
    {
        var json = """
            {
              "format": { "duration": "245.0" },
              "streams": [
                { "codec_type": "audio", "codec_name": "aac", "bit_rate": "128000" }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("4:05 · M4A · AAC 128 kbps", MediaDetailsFormatter.Format(details, "song.m4a"));
    }

    [Fact]
    public void Format_Portrait_UsesSmallerDimension()
    {
        var json = """
            {
              "format": { "duration": "60.0" },
              "streams": [
                { "codec_type": "video", "codec_name": "vp9", "width": 1080, "height": 1920 }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("1:00 · 1080p · WEBM · VP9", MediaDetailsFormatter.Format(details, "clip.webm"));
    }

    [Fact]
    public void Format_OverOneHour_IncludesHours()
    {
        var json = """
            {
              "format": { "duration": "3723.0" },
              "streams": [
                { "codec_type": "video", "codec_name": "av1", "width": 1280, "height": 720 },
                { "codec_type": "audio", "codec_name": "opus" }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("1:02:03 · 720p · MKV · AV1/Opus", MediaDetailsFormatter.Format(details, "film.mkv"));
    }

    [Fact]
    public void Format_MissingFields_NoDanglingSeparators()
    {
        var json = """{ "format": { }, "streams": [] }""";
        var details = MediaDetailsFormatter.Parse(json)!;
        // Only the container (from the file name) is present; no dangling " · ".
        Assert.Equal("MP4", MediaDetailsFormatter.Format(details, "x.mp4"));
    }

    [Fact]
    public void Format_AttachedPicIgnored_AudioOnly()
    {
        var json = """
            {
              "format": { "duration": "245.0" },
              "streams": [
                { "codec_type": "video", "codec_name": "mjpeg", "width": 500, "height": 500,
                  "disposition": { "attached_pic": 1 } },
                { "codec_type": "audio", "codec_name": "aac", "bit_rate": "128000" }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("4:05 · M4A · AAC 128 kbps", MediaDetailsFormatter.Format(details, "song.m4a"));
    }

    [Fact]
    public void Parse_InvalidDuration_ReturnsNullDetails()
    {
        var json = """{ "format": { "duration": "not-a-time" }, "streams": [] }""";
        var details = MediaDetailsFormatter.Parse(json);
        Assert.NotNull(details);
        Assert.Null(details.Duration);
    }

    [Fact]
    public void Format_UnknownCodec_UpperCased()
    {
        var json = """
            {
              "format": { "duration": "10.0" },
              "streams": [
                { "codec_type": "video", "codec_name": "abc123", "width": 640, "height": 480 }
              ]
            }
            """;
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal("0:10 · 480p · MOV · ABC123", MediaDetailsFormatter.Format(details, "x.mov"));
    }

    [Fact]
    public void Parse_BadJson_ReturnsNull()
    {
        Assert.Null(MediaDetailsFormatter.Parse("{ not valid json"));
        Assert.Null(MediaDetailsFormatter.Parse(""));
        Assert.Null(MediaDetailsFormatter.Parse("   "));
    }
}

public class MediaDetailsServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FakeRunner _runner = new();
    private readonly MediaDetailsService _service;

    public MediaDetailsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "yt-dlp_md_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _service = new MediaDetailsService(
            _runner,
            Microsoft.Extensions.Options.Options.Create(new YtDlpOptions { FfprobePath = "ffprobe" }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MediaDetailsService>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public async Task GetAsync_CacheHit_RunnerCalledOnce()
    {
        var file = Path.Combine(_tempDir, "video.mp4");
        File.WriteAllText(file, "data");
        _runner.Handler = (_, _, _) => Task.FromResult<string?>("""
            { "format": { "duration": "10.0" }, "streams": [ { "codec_type": "video", "codec_name": "h264", "width": 1280, "height": 720 } ] }
            """);

        var first = await _service.GetAsync(file, CancellationToken.None);
        var second = await _service.GetAsync(file, CancellationToken.None);

        Assert.NotNull(first);
        Assert.Single(_runner.Calls);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task GetAsync_DifferentSizeOrMtime_ReProbes()
    {
        var file = Path.Combine(_tempDir, "video.mp4");
        File.WriteAllText(file, "data");
        _runner.Handler = (_, _, _) => Task.FromResult<string?>("""
            { "format": { "duration": "10.0" }, "streams": [] }
            """);

        await _service.GetAsync(file, CancellationToken.None);
        File.SetLastWriteTimeUtc(file, DateTimeOffset.UtcNow.AddSeconds(5).DateTime);
        await _service.GetAsync(file, CancellationToken.None);

        Assert.Equal(2, _runner.Calls.Count);
    }

    [Fact]
    public async Task GetAsync_Timeout_ReturnsNull()
    {
        var file = Path.Combine(_tempDir, "video.mp4");
        File.WriteAllText(file, "data");
        var never = new TaskCompletionSource<string?>();
        _runner.Handler = (_, _, _) => never.Task;

        var result = await _service.GetAsync(file, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_CancelledProbeThenRetry_ReProbesAndReturnsDetails()
    {
        var file = Path.Combine(_tempDir, "video.mp4");
        File.WriteAllText(file, "data");

        var first = new TaskCompletionSource<string?>();
        var cts = new CancellationTokenSource();
        _runner.Handler = (_, _, _) => first.Task;

        // Cancel mid-probe: must return null and NOT cache it.
        var probeTask = _service.GetAsync(file, cts.Token);
        cts.Cancel();
        Assert.Null(await probeTask);
        Assert.Single(_runner.Calls);

        // Retry without cancellation: must re-probe and return details.
        _runner.Handler = (_, _, _) => Task.FromResult<string?>("""
            { "format": { "duration": "10.0" }, "streams": [ { "codec_type": "video", "codec_name": "h264", "width": 1280, "height": 720 } ] }
            """);
        var result = await _service.GetAsync(file, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, _runner.Calls.Count);
    }

    [Fact]
    public async Task GetAsync_FailureRetriedAfterShortTtl()
    {
        // Inject a tiny failure TTL so the test does not wait minutes.
        var failingService = new MediaDetailsService(
            _runner,
            Microsoft.Extensions.Options.Options.Create(new YtDlpOptions { FfprobePath = "ffprobe" }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MediaDetailsService>.Instance,
            cacheCap: 2000,
            failureTtl: TimeSpan.FromMilliseconds(100),
            now: () => DateTimeOffset.UtcNow);

        var file = Path.Combine(_tempDir, "video.mp4");
        File.WriteAllText(file, "data");

        var callCount = 0;
        _runner.Handler = (_, _, _) =>
        {
            callCount++;
            return Task.FromResult<string?>(callCount >= 2
                ? """
                    { "format": { "duration": "10.0" }, "streams": [] }
                    """
                : null);
        };

        // First call: probes, fails, caches null with short TTL.
        Assert.Null(await failingService.GetAsync(file, CancellationToken.None));
        Assert.Equal(1, callCount);

        // Second call within TTL: returns cached null, no new probe.
        Assert.Null(await failingService.GetAsync(file, CancellationToken.None));
        Assert.Equal(1, callCount);

        // Wait past TTL.
        await Task.Delay(150);

        // Third call: TTL expired, re-probes and now succeeds.
        var result = await failingService.GetAsync(file, CancellationToken.None);
        Assert.NotNull(result);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task GetAsync_CacheCapEvictsOldest()
    {
        // Inject a tiny cache cap (2) via the internal constructor so eviction is exercised.
        var evictingService = new MediaDetailsService(
            _runner,
            Microsoft.Extensions.Options.Options.Create(new YtDlpOptions { FfprobePath = "ffprobe" }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<MediaDetailsService>.Instance,
            cacheCap: 2,
            failureTtl: TimeSpan.FromMinutes(5),
            now: () => DateTimeOffset.UtcNow);

        var files = Enumerable.Range(0, 3).Select(i => Path.Combine(_tempDir, $"video{i}.mp4")).ToList();
        foreach (var f in files) File.WriteAllText(f, "data");
        _runner.Handler = (_, _, _) => Task.FromResult<string?>("""
            { "format": { "duration": "10.0" }, "streams": [] }
            """);

        // A and B fill the cap of 2.
        await evictingService.GetAsync(files[0], CancellationToken.None); // call 1
        await evictingService.GetAsync(files[1], CancellationToken.None); // call 2

        // C evicts the oldest entry (A).
        await evictingService.GetAsync(files[2], CancellationToken.None); // call 3

        // Re-probing A (evicted) must re-probe.
        await evictingService.GetAsync(files[0], CancellationToken.None); // call 4 (A re-probed)

        Assert.Equal(4, _runner.Calls.Count);
    }

    [Fact]
    public async Task GetAsync_ConcurrencyCapped_AllComplete()
    {
        var files = Enumerable.Range(0, 5).Select(i => Path.Combine(_tempDir, $"video{i}.mp4")).ToList();
        foreach (var f in files) File.WriteAllText(f, "data");
        var started = 0;
        var maxConcurrent = 0;
        var running = 0;
        var allDone = new TaskCompletionSource<bool>();

        _runner.Handler = async (_, _, _) =>
        {
            Interlocked.Increment(ref started);
            var r = Interlocked.Increment(ref running);
            if (r > maxConcurrent) maxConcurrent = r;
            // Hold briefly so concurrent calls overlap.
            await Task.Delay(50);
            Interlocked.Decrement(ref running);
            if (started == files.Count) allDone.TrySetResult(true);
            return """{ "format": { "duration": "10.0" }, "streams": [] }""";
        };

        var tasks = files.Select(f => _service.GetAsync(f, CancellationToken.None)).ToList();
        await Task.WhenAll(tasks);

        Assert.Equal(files.Count, started);
        Assert.True(maxConcurrent <= 2, $"Expected max concurrency <= 2, was {maxConcurrent}");
        foreach (var t in tasks)
            Assert.NotNull(await t);
    }

    private sealed class FakeRunner : IMediaDetailsRunner
    {
        public List<(string Executable, IReadOnlyList<string> Arguments, CancellationToken Ct)> Calls = new();
        public Func<string, IReadOnlyList<string>, CancellationToken, Task<string?>>? Handler;

        public Task<string?> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken ct)
        {
            Calls.Add((executable, arguments, ct));
            return Handler is { } h ? h(executable, arguments, ct) : Task.FromResult<string?>(null);
        }
    }
}
