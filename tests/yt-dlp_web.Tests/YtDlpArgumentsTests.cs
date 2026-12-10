namespace yt_dlp_web.Tests;

using System.Text.RegularExpressions;
using yt_dlp_web.Services;

public class YtDlpArgumentsTests
{
    [Fact]
    public void BuildPreview_ValidatesAndPlacesUrlAfterSeparator()
    {
        var uri = new Uri("https://example.com/video");
        var args = YtDlpArguments.BuildPreview(uri, null);
        Assert.Equal(uri.AbsoluteUri, args[^1]);
        Assert.Equal("--", args[^2]);
        Assert.Contains("--dump-single-json", args);
        Assert.DoesNotContain("--cookies", args);
        Assert.Throws<ArgumentException>(() => YtDlpArguments.BuildPreview(new Uri("file:///tmp/video"), null));
        Assert.Contains("--cookies", YtDlpArguments.BuildPreview(uri, null, "/tmp/cookies"));
    }
    [Fact]
    public void CookiesPathIsOneArgumentBeforeUrlSeparator()
    {
        var uri = new Uri("https://www.youtube.com/watch?v=test");
        var arguments = YtDlpArguments.Build(new DownloadRequest(), uri, "out", null, "/tmp/private path/cookies.txt");
        Assert.Equal(new[] { "--cookies", "/tmp/private path/cookies.txt", "--", uri.AbsoluteUri }, arguments.TakeLast(4));
        Assert.Single(arguments, arg => arg == "--ignore-config");
        var anonymous = YtDlpArguments.Build(new DownloadRequest(), uri, "out", null);
        Assert.DoesNotContain("--cookies", anonymous);
        Assert.Single(anonymous, arg => arg == "--ignore-config");
    }

    [Fact]
    public void Build_RequestsTitleAndProgressInOneTemplate()
    {
        var args = YtDlpArguments.Build(new DownloadRequest(), new Uri("https://example.com/video"), "out", null);

        Assert.Contains(ProgressParser.Template, args);
        Assert.Single(args, arg => arg == "--progress-template");
        Assert.Single(args, arg => arg == "--encoding");
        Assert.Equal("utf-8", args[args.IndexOf("--encoding") + 1]);
        Assert.EndsWith("|%(info.title)s", ProgressParser.Template);
        Assert.StartsWith("download-progress:", ProgressParser.Template);
    }

    [Fact]
    public void Validate_MaliciousUrl_IsEscapedIntoASingleArgument()
    {
        var req = new DownloadRequest { Url = "https://youtu.be/x\" --exec \"before_dl:sh -c 'id'\"" };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);
        Assert.DoesNotContain("--exec", args);
        Assert.Equal("--", args[^2]);
        Assert.Equal("https://youtu.be/x%22%20--exec%20%22before_dl:sh%20-c%20'id'%22", args[^1]);
    }

    [Theory]
    [InlineData(null, "Missing url")]
    [InlineData("", "Missing url")]
    [InlineData("ftp://x/y", "Invalid url")]
    [InlineData("not a url", "Invalid url")]
    public void Validate_RejectsMissingOrNonHttpUrl(string? url, string expectedError)
    {
        var req = new DownloadRequest { Url = url };
        var error = YtDlpArguments.Validate(req, out var uri);
        Assert.Equal(expectedError, error);
        Assert.Null(uri);
    }

    [Theory]
    [InlineData("http://127.0.0.1/video")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://192.168.1.5/video")]
    [InlineData("http://172.31.4.5/video")]
    [InlineData("http://[::1]/video")]
    [InlineData("http://[fe80::1]/video")]
    [InlineData("http://[fc00::1]/video")]
    [InlineData("http://[::ffff:127.0.0.1]/video")]
    [InlineData("http://localhost/video")]
    [InlineData("http://0.1.2.3/video")]
    [InlineData("http://metadata.google.internal/computeMetadata/v1/")]
    [InlineData("http://service.internal/video")]
    public void Validate_RejectsPrivateNetworkUrlsUnlessEnabled(string url)
    {
        var request = new DownloadRequest { Url = url };
        Assert.Equal("Private network URLs are not allowed", YtDlpArguments.Validate(request, out _));
        Assert.Null(YtDlpArguments.Validate(request, out _, allowPrivateNetworkUrls: true));
    }

    [Theory]
    [InlineData("https://example.com/video")]
    [InlineData("http://8.8.8.8/video")]
    public void Validate_AllowsPublicUrls(string url) =>
        Assert.Null(YtDlpArguments.Validate(new DownloadRequest { Url = url }, out _));

    [Fact]
    public void Validate_OverlongHostnameDoesNotThrow()
    {
        var url = "https://" + new string('a', 300) + ".example/video";
        Assert.Equal("Invalid url", YtDlpArguments.Validate(new DownloadRequest { Url = url }, out _));
    }

    [Fact]
    public void Validate_RejectsUnknownAudioFormat()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            AudioFormat = "mp3 --exec x"
        };
        var error = YtDlpArguments.Validate(req, out _);
        Assert.Equal("Unsupported audio format", error);
    }

    [Fact]
    public void Validate_RejectsUnknownSubtitleLanguage()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            SubLangs = "en,--exec"
        };
        var error = YtDlpArguments.Validate(req, out _);
        Assert.Equal("Unsupported subtitle language", error);
    }

    [Theory]
    [InlineData("--exec")]
    [InlineData("best video")]
    [InlineData("b\"")]
    public void Validate_RejectsBadFormat(string format)
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            Format = format
        };
        var error = YtDlpArguments.Validate(req, out _);
        Assert.Equal("Invalid format", error);
    }

    [Fact]
    public void Validate_AcceptsTypicalFormatSelector()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            Format = "bv*[height<=1080]+ba/b"
        };
        var error = YtDlpArguments.Validate(req, out var uri);
        Assert.Null(error);
        Assert.NotNull(uri);
    }

    [Theory]
    [InlineData("best", null, null)]
    [InlineData("2160", "-f", "bv*[height<=2160]+ba/b[height<=2160]")]
    [InlineData("1440", "-f", "bv*[height<=1440]+ba/b[height<=1440]")]
    [InlineData("1080", "-f", "bv*[height<=1080]+ba/b[height<=1080]")]
    [InlineData("720", "-f", "bv*[height<=720]+ba/b[height<=720]")]
    [InlineData("480", "-f", "bv*[height<=480]+ba/b[height<=480]")]
    [InlineData("smallest", "-S", "+size,+br,+res,+fps")]
    public void Build_MapsQualityToFixedYtDlpOptions(string quality, string? option, string? value)
    {
        var req = new DownloadRequest { Url = "https://example.com/video", Quality = quality };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        if (option is null) Assert.DoesNotContain("-f", args);
        else Assert.Equal(value, args[args.IndexOf(option) + 1]);
    }

    [Fact]
    public void Validate_RejectsUnknownQualityAndQualityWithFormat()
    {
        Assert.Equal("Unsupported quality", YtDlpArguments.Validate(new DownloadRequest { Url = "https://example.com", Quality = "1080 --exec" }, out _));
        Assert.Equal("Unsupported quality", YtDlpArguments.Validate(new DownloadRequest { Url = "https://example.com", Quality = "4320" }, out _));
        Assert.Equal("Quality and format cannot be used together", YtDlpArguments.Validate(new DownloadRequest { Url = "https://example.com", Quality = "720", Format = "best" }, out _));
    }

    [Theory]
    [InlineData("2160")]
    [InlineData("1440")]
    public void Validate_AcceptsHighQualityOptions(string quality)
    {
        var req = new DownloadRequest { Url = "https://example.com", Quality = quality };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        Assert.NotNull(uri);
    }

    [Theory]
    [InlineData("2160", "res,ext:mp4:m4a")]
    [InlineData("1440", "res,ext:mp4:m4a")]
    [InlineData("1080", "ext:mp4:m4a")]
    [InlineData("720", "ext:mp4:m4a")]
    public void Build_QualityWithPreferMp4SortsResolutionFirstFor1440And2160Only(string quality, string expectedSort)
    {
        var req = new DownloadRequest { Url = "https://example.com", Quality = quality, PreferMp4 = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        Assert.Equal(expectedSort, args[args.IndexOf("-S") + 1]);
        Assert.Equal("mp4", args[args.IndexOf("--merge-output-format") + 1]);
    }

    [Fact]
    public void Build_HighQualityWithPreferMp4KeepsHeightCapFormat()
    {
        var req = new DownloadRequest { Url = "https://example.com", Quality = "2160", PreferMp4 = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        Assert.Equal("bv*[height<=2160]+ba/b[height<=2160]", args[args.IndexOf("-f") + 1]);
    }

    [Theory]
    [InlineData("ERROR: Postprocessing: Supported filetypes for thumbnail embedding are: mp3, mkv/mka, ogg/opus/flac, m4a/mp4/m4v/mov", true)]
    [InlineData("ERROR: Postprocessing: ffmpeg exited with code 1", false)]
    public void IsUnsupportedThumbnailEmbeddingError_MatchesOnlyThatPostprocessingError(string output, bool expected)
    {
        Assert.Equal(expected, DownloadService.IsUnsupportedThumbnailEmbeddingError(output));
    }

    [Fact]
    public void Build_AudioIgnoresQualityAndVideoPrefersMp4()
    {
        var audio = new DownloadRequest { Url = "https://example.com", ExtractAudio = true, Quality = "720", PreferMp4 = true };
        Assert.Null(YtDlpArguments.Validate(audio, out var audioUri));
        var audioArgs = YtDlpArguments.Build(audio, audioUri!, "out", null);
        Assert.DoesNotContain("-f", audioArgs);
        Assert.DoesNotContain("--merge-output-format", audioArgs);

        var video = new DownloadRequest { Url = "https://example.com", PreferMp4 = true };
        Assert.Null(YtDlpArguments.Validate(video, out var videoUri));
        var videoArgs = YtDlpArguments.Build(video, videoUri!, "out", null);
        Assert.Contains("ext:mp4:m4a", videoArgs);
        Assert.Equal("mp4", videoArgs[videoArgs.IndexOf("--merge-output-format") + 1]);
    }

    [Fact]
    public void Build_SmallestWithPreferMp4UsesOneCombinedSortSelector()
    {
        var req = new DownloadRequest { Url = "https://example.com", Quality = "smallest", PreferMp4 = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        Assert.Equal(1, args.Count(arg => arg == "-S"));
        Assert.Equal("ext:mp4:m4a,+size,+br,+res,+fps", args[args.IndexOf("-S") + 1]);
    }

    [Theory]
    [InlineData("EmbedMetadata", "--embed-metadata")]
    [InlineData("EmbedChapters", "--embed-chapters")]
    [InlineData("EmbedThumbnail", "--embed-thumbnail")]
    [InlineData("EmbedSubs", "--embed-subs")]
    public void Build_AddsRequestedEmbeddingOption(string property, string option)
    {
        var req = new DownloadRequest { Url = "https://example.com", SubLangs = "all" };
        typeof(DownloadRequest).GetProperty(property)!.SetValue(req, true);
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains(option, args);
        if (property == "EmbedThumbnail") Assert.Contains("jpg", args);
        if (property == "EmbedSubs")
        {
            Assert.Contains("--write-subs", args);
            Assert.DoesNotContain("--write-auto-subs", args);
            Assert.Equal("all", args[args.IndexOf("--sub-langs") + 1]);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("en")]
    public void Build_EmbedSubsRequestsAutoSubsForEnglish(string? subLangs)
    {
        var req = new DownloadRequest { Url = "https://example.com", EmbedSubs = true, SubLangs = subLangs };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        Assert.Equal(YtDlpArguments.EnglishSubLangs, args[args.IndexOf("--sub-langs") + 1]);
        Assert.Contains("--write-auto-subs", args);
    }

    [Fact]
    public void Build_ExtractAudio_AddsAudioOptions()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            ExtractAudio = true,
            AudioFormat = "m4a"
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);
        var xIndex = args.IndexOf("-x");
        Assert.True(xIndex >= 0);
        Assert.Equal("--audio-format", args[xIndex + 1]);
        Assert.Equal("m4a", args[xIndex + 2]);
    }

    [Fact]
    public void Build_DefaultsAudioAndSubtitleValues()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            ExtractAudio = true,
            AudioFormat = null,
            DownloadSubs = true,
            SubLangs = null
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);

        var audioIndex = args.IndexOf("--audio-format");
        Assert.True(audioIndex >= 0);
        Assert.Equal("mp3", args[audioIndex + 1]);

        var subsIndex = args.IndexOf("--sub-langs");
        Assert.True(subsIndex >= 0);
        Assert.Equal(YtDlpArguments.EnglishSubLangs, args[subsIndex + 1]);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("all")]
    public void Build_MapsSubtitleLanguages(string subLangs)
    {
        var expected = subLangs == "all" ? "all" : YtDlpArguments.EnglishSubLangs;
        var req = new DownloadRequest
        {
            Url = "https://example.com/video",
            DownloadSubs = true,
            SubLangs = subLangs
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);

        var subsIndex = args.IndexOf("--sub-langs");
        Assert.True(subsIndex >= 0);
        Assert.Equal(expected, args[subsIndex + 1]);
    }

    [Fact]
    public void EnglishSubLangs_KeepsRealEnglishAndOrigButSkipsTranslations()
    {
        // Offline selector fixture mirroring yt-dlp's orderedSet_from_options:
        // entries processed in order, each a case-insensitive full-match regex,
        // a leading "-" removes already-selected matches.
        var available = new[]
        {
            "en", "en-orig", "en-US", "en-GB", "en-AU", "en-CA", "en-KE", "en-ZA", "en-IE",
            "en-NG", "en-IN", "en-001", "en-x-autogen",
            "en-ar", "en-de", "en-es", "en-fr", "en-it", "en-ja", "en-en", "en-de-DE",
            "en-zh-Hans", "en-pt-BR", "en-es-ES", "fr", "ar-orig"
        };
        var selected = YtDlpSelect(YtDlpArguments.EnglishSubLangs, available);

        Assert.All(
            new[]
            {
                "en", "en-orig", "en-US", "en-GB", "en-AU", "en-CA", "en-KE", "en-ZA",
                "en-IE", "en-NG", "en-IN", "en-001", "en-x-autogen"
            },
            code => Assert.Contains(code, selected));
        Assert.All(
            new[]
            {
                "en-ar", "en-de", "en-es", "en-fr", "en-it", "en-ja", "en-en", "en-de-DE",
                "en-zh-Hans", "en-pt-BR", "en-es-ES", "fr", "ar-orig"
            },
            code => Assert.DoesNotContain(code, selected));
    }

    // yt-dlp orderedSet_from_options(use_regex: true) over the available codes.
    private static IReadOnlyList<string> YtDlpSelect(string subLangs, IReadOnlyList<string> available)
    {
        var requested = new List<string>();
        foreach (var raw in subLangs.Split(','))
        {
            var discard = raw.StartsWith('-');
            var pattern = discard ? raw[1..] : raw;
            var matches = available
                .Where(code => Regex.IsMatch(code, $"\\A(?:{pattern})\\z", RegexOptions.IgnoreCase))
                .ToArray();
            if (discard)
            {
                requested.RemoveAll(code => matches.Contains(code));
            }
            else
            {
                foreach (var code in matches)
                    if (!requested.Contains(code)) requested.Add(code);
            }
        }
        return requested;
    }

    [Fact]
    public void Build_ChoosesJsRuntime()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/video"
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));

        var argsWithDeno = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", "/d/deno");
        var denoIndex = argsWithDeno.IndexOf("--js-runtimes");
        Assert.True(denoIndex >= 0);
        Assert.Equal("deno:/d/deno", argsWithDeno[denoIndex + 1]);

        var argsWithoutDeno = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);
        var nodeIndex = argsWithoutDeno.IndexOf("--js-runtimes");
        Assert.True(nodeIndex >= 0);
        Assert.Equal("node", argsWithoutDeno[nodeIndex + 1]);
        Assert.Single(argsWithoutDeno, a => a == "--js-runtimes");
    }

    [Fact]
    public void OutputTemplate_TruncatesTitle()
    {
        var token = "20261004_120000_12345678";
        var template = YtDlpArguments.OutputTemplate("/downloads", token);
        Assert.Contains("%(title).150B_" + token + ".%(ext)s", template);
    }

    [Fact]
    public void NewJobToken_IsUniqueWithinOneSecond()
    {
        var tokens = new HashSet<string>();
        for (int i = 0; i < 1000; i++)
        {
            tokens.Add(YtDlpArguments.NewJobToken());
        }
        Assert.Equal(1000, tokens.Count);
    }

    [Fact]
    public void Build_DisablesPlaylistsAndLiveStreams()
    {
        var req = new DownloadRequest { Url = "https://example.com/video" };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "/dl/%(title)s.%(ext)s", null);

        Assert.Contains("--no-playlist", args);
        Assert.Contains("--no-mtime", args);

        var matchFilterIndex = args.IndexOf("--match-filter");
        Assert.True(matchFilterIndex >= 0);
        Assert.Equal("!is_live", args[matchFilterIndex + 1]);

        var dashDashIndex = args.IndexOf("--");
        Assert.True(matchFilterIndex < dashDashIndex);
    }
}

