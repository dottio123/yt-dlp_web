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
    public void Format_MissingFields_EmitsEmptyParts()
    {
        var json = """{ "format": { }, "streams": [] }""";
        var details = MediaDetailsFormatter.Parse(json)!;
        Assert.Equal(" ·  · MP4 · ", MediaDetailsFormatter.Format(details, "x.mp4"));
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
