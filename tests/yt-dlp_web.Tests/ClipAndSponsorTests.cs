namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class ClipAndSponsorTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("90", 90)]
    [InlineData("1:30", 90)]
    [InlineData("01:30", 90)]
    [InlineData("0:01:30", 90)]
    [InlineData("1:00:00", 3600)]
    [InlineData("90:00", 5400)]
    [InlineData(" 1:30 ", 90)]
    public void TryParseTime_AcceptsSupportedFormats(string text, int expected)
    {
        Assert.True(ClipRange.TryParseTime(text, out var seconds));
        Assert.Equal(expected, seconds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("1:90")]
    [InlineData("1:2:3:4")]
    [InlineData("1::30")]
    [InlineData("1:30x")]
    [InlineData("+90")]
    public void TryParseTime_RejectsOtherInput(string text)
    {
        Assert.False(ClipRange.TryParseTime(text, out _));
    }

    [Fact]
    public void Parse_BothBlank_MeansNoClip()
    {
        Assert.Null(ClipRange.Parse(null, "  "));
        Assert.Null(ClipRange.Parse("", ""));
    }

    [Fact]
    public void Parse_StartOnly_RunsToInfinity()
    {
        var range = ClipRange.Parse("1:30", null);
        Assert.NotNull(range);
        Assert.Equal(90, range!.Start);
        Assert.Null(range.End);
        Assert.Equal("*90-inf", range.DownloadSection);
        Assert.Equal(" (clip 1m30s-end)", range.Suffix);
    }

    [Fact]
    public void Parse_EndOnly_StartsAtZero()
    {
        var range = ClipRange.Parse(null, "2:05");
        Assert.NotNull(range);
        Assert.Equal(0, range!.Start);
        Assert.Equal(125, range.End);
        Assert.Equal("*0-125", range.DownloadSection);
        Assert.Equal(" (clip 0s-2m05s)", range.Suffix);
    }

    [Fact]
    public void Parse_BothBounds_NormalizesAndFormatsSuffix()
    {
        var range = ClipRange.Parse("1:30", "2:05");
        Assert.NotNull(range);
        Assert.Equal("*90-125", range!.DownloadSection);
        Assert.Equal(" (clip 1m30s-2m05s)", range.Suffix);
        Assert.Equal(" (clip 1h02m05s-1h02m06s)", ClipRange.Parse("1:02:05", "1:02:06")!.Suffix);
    }

    [Theory]
    [InlineData("abc", null)]
    [InlineData(null, "abc")]
    [InlineData("2:00", "1:00")]
    [InlineData("1:00", "1:00")]
    [InlineData("0", "0")]
    public void Validate_RejectsBadClipRange(string? start, string? end)
    {
        Assert.NotNull(ClipRange.Validate(start, end));
    }

    [Fact]
    public void Validate_AcceptsGoodClipRange()
    {
        Assert.Null(ClipRange.Validate("1:30", "2:05"));
        Assert.Null(ClipRange.Validate(null, "2:05"));
        Assert.Null(ClipRange.Validate("1:30", null));
        Assert.Null(ClipRange.Validate(null, null));
    }

    [Fact]
    public void Validate_ReturnsSpecificClipErrors()
    {
        Assert.Equal("Invalid clip start time", ClipRange.Validate("abc", null));
        Assert.Equal("Invalid clip end time", ClipRange.Validate(null, "abc"));
        Assert.Equal("Clip end must be after clip start", ClipRange.Validate("2:00", "1:00"));
    }

    [Fact]
    public void Build_EmitsDownloadSectionsAndKeyframes()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            ClipStart = "1:30",
            ClipEnd = "2:05"
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        var index = args.IndexOf("--download-sections");
        Assert.True(index >= 0);
        Assert.Equal("*90-125", args[index + 1]);
        Assert.Contains("--force-keyframes-at-cuts", args);
    }

    [Fact]
    public void Build_OpenEndedClip_UsesInf()
    {
        var startOnly = new DownloadRequest { Url = "https://example.com/v", ClipStart = "90" };
        Assert.Null(YtDlpArguments.Validate(startOnly, out var uri));
        var args = YtDlpArguments.Build(startOnly, uri!, "out", null);
        Assert.Equal("*90-inf", args[args.IndexOf("--download-sections") + 1]);

        var endOnly = new DownloadRequest { Url = "https://example.com/v", ClipEnd = "2:05" };
        Assert.Null(YtDlpArguments.Validate(endOnly, out uri));
        var endArgs = YtDlpArguments.Build(endOnly, uri!, "out", null);
        Assert.Equal("*0-125", endArgs[endArgs.IndexOf("--download-sections") + 1]);
    }

    [Fact]
    public void Build_NoClip_AddsNoSectionOptions()
    {
        var req = new DownloadRequest { Url = "https://example.com/v" };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.DoesNotContain("--download-sections", args);
        Assert.DoesNotContain("--force-keyframes-at-cuts", args);
    }

    [Fact]
    public void Build_NoClip_EmbedsSubtitles()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", EmbedSubs = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--write-subs", args);
        Assert.Contains("--embed-subs", args);
    }

    // yt-dlp embeds the whole-video subtitle track, which makes a clipped file report the
    // original length, so clipped downloads keep subtitles as cut sidecar files instead.
    [Fact]
    public void Build_ClipWithEmbedSubs_KeepsSubtitlesAsFiles()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            ClipStart = "1:19",
            ClipEnd = "4:00",
            EmbedSubs = true
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--write-subs", args);
        Assert.Contains("--write-auto-subs", args);
        Assert.DoesNotContain("--embed-subs", args);
        Assert.Equal("*79-240", args[args.IndexOf("--download-sections") + 1]);
    }

    [Fact]
    public void Build_ClipWithDownloadSubs_StillWritesSubtitles()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", ClipStart = "90", DownloadSubs = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--write-subs", args);
        Assert.DoesNotContain("--embed-subs", args);
    }

    // Chapter times describe the whole video, so clipped files never embed them, even when the
    // chapters would come from --embed-metadata or --sponsorblock-mark instead of --embed-chapters.
    [Fact]
    public void Build_ClipSuppressesChapters()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            ClipStart = "1:19",
            ClipEnd = "4:00",
            EmbedMetadata = true,
            EmbedChapters = true
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--embed-metadata", args);
        Assert.DoesNotContain("--embed-chapters", args);
        Assert.Contains("--no-embed-chapters", args);
        Assert.True(args.IndexOf("--no-embed-chapters") > args.IndexOf("--embed-metadata"));
    }

    [Fact]
    public void Build_ClipWithSponsorBlockMark_SuppressesImpliedChapters()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            ClipStart = "1:19",
            ClipEnd = "4:00",
            SponsorBlockMode = "mark",
            SponsorBlockCategories = ["sponsor"]
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--sponsorblock-mark", args);
        Assert.Contains("--no-embed-chapters", args);
        Assert.DoesNotContain("--embed-chapters", args);
    }

    [Fact]
    public void Build_ClipWithoutEmbedOptions_StillSuppressesChapters()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", ClipStart = "1:19", ClipEnd = "4:00" };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--no-embed-chapters", args);
        Assert.DoesNotContain("--embed-chapters", args);
    }

    [Fact]
    public void Build_NoClip_EmbedsChapters()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", EmbedChapters = true };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.Contains("--embed-chapters", args);
        Assert.DoesNotContain("--no-embed-chapters", args);
    }

    [Theory]
    [InlineData("remove", "--sponsorblock-remove")]
    [InlineData("mark", "--sponsorblock-mark")]
    public void Build_EmitsSponsorBlockOptionInAllowListOrder(string mode, string option)
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            SponsorBlockMode = mode,
            SponsorBlockCategories = ["music_offtopic", "sponsor", "sponsor"]
        };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);

        var index = args.IndexOf(option);
        Assert.True(index >= 0);
        Assert.Equal("sponsor,music_offtopic", args[index + 1]);
        Assert.DoesNotContain(option == "--sponsorblock-remove" ? "--sponsorblock-mark" : "--sponsorblock-remove", args);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("off")]
    [InlineData("OFF")]
    public void Build_SponsorBlockOff_AddsNoOption(string? mode)
    {
        var req = new DownloadRequest { Url = "https://example.com/v", SponsorBlockMode = mode! };
        Assert.Null(YtDlpArguments.Validate(req, out var uri));
        var args = YtDlpArguments.Build(req, uri!, "out", null);
        Assert.DoesNotContain("--sponsorblock-remove", args);
        Assert.DoesNotContain("--sponsorblock-mark", args);
    }

    [Fact]
    public void Validate_RejectsUnknownSponsorBlockMode()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", SponsorBlockMode = "delete" };
        Assert.Equal("Unsupported sponsor block mode", YtDlpArguments.Validate(req, out _));
    }

    [Fact]
    public void Validate_RejectsCategoriesOutsideAllowList()
    {
        var req = new DownloadRequest
        {
            Url = "https://example.com/v",
            SponsorBlockMode = "remove",
            SponsorBlockCategories = ["sponsor", "--exec"]
        };
        Assert.Equal("Unsupported sponsor block category", YtDlpArguments.Validate(req, out _));
    }

    [Fact]
    public void Validate_RejectsActiveModeWithoutCategories()
    {
        var req = new DownloadRequest { Url = "https://example.com/v", SponsorBlockMode = "remove" };
        Assert.Equal("No sponsor block categories selected", YtDlpArguments.Validate(req, out _));

        req.SponsorBlockCategories = [];
        Assert.Equal("No sponsor block categories selected", YtDlpArguments.Validate(req, out _));
    }

    [Fact]
    public void OutputTemplate_IncludesClipSuffixFromNormalizedTimes()
    {
        var token = "20261209_120000_12345678";
        var req = new DownloadRequest { Url = "https://example.com/v", ClipStart = "1:30", ClipEnd = "2:05" };
        var template = YtDlpArguments.OutputTemplate("/downloads", token, YtDlpArguments.ClipSuffix(req));
        Assert.Contains($"%(title).150B (clip 1m30s-2m05s)_{token}.%(ext)s", template);
    }

    [Fact]
    public void OutputTemplate_WithoutClip_KeepsOldShape()
    {
        var token = "20261209_120000_12345678";
        var template = YtDlpArguments.OutputTemplate("/downloads", token);
        Assert.Contains($"%(title).150B_{token}.%(ext)s", template);
    }

    [Fact]
    public void ClipSuffix_IsNullWithoutClip()
    {
        Assert.Null(YtDlpArguments.ClipSuffix(new DownloadRequest { Url = "https://example.com/v" }));
    }
}
