namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class SubtitleClipperTests
{
    private const string Vtt = """
        WEBVTT
        Kind: captions
        Language: en

        00:01:10.000 --> 00:01:20.000
        crossing the start

        00:01:30.000 --> 00:01:35.500
        inside the clip

        00:03:59.000 --> 00:04:30.000
        crossing the end

        00:04:00.000 --> 00:04:05.000
        after the clip

        """;

    [Fact]
    public void Clip_ShiftsCuesToClipStartAndDropsOutsideCues()
    {
        var clipped = SubtitleClipper.Clip(Vtt, 79, 240);

        Assert.Contains("WEBVTT\nKind: captions\nLanguage: en", clipped);
        Assert.Contains("00:00:00.000 --> 00:00:01.000\ncrossing the start", clipped);
        Assert.Contains("00:00:11.000 --> 00:00:16.500\ninside the clip", clipped);
        Assert.Contains("00:02:40.000 --> 00:02:41.000\ncrossing the end", clipped);
        Assert.DoesNotContain("after the clip", clipped);
    }

    [Fact]
    public void Clip_KeepsSrtSeperatorAndDropsUnusedCueNumbers()
    {
        var srt = "1\n00:01:30,000 --> 00:01:35,000\nHello\n\n2\n00:05:00,000 --> 00:05:02,000\nLater\n\n";

        var clipped = SubtitleClipper.Clip(srt, 60, 300);

        Assert.Contains("1\n00:00:30,000 --> 00:00:35,000\nHello", clipped);
        Assert.DoesNotContain("Later", clipped);
        Assert.DoesNotContain("\n2\n", clipped);
    }

    [Fact]
    public void Clip_StartOnly_ShiftsWithoutDropping()
    {
        var srt = "1\n00:05:00,000 --> 00:05:02,000\nLater\n\n";

        var clipped = SubtitleClipper.Clip(srt, 60, null);

        Assert.Contains("00:04:00,000 --> 00:04:02,000\nLater", clipped);
    }

    [Fact]
    public void Clip_EndOnly_DropsCuesPastTheEnd()
    {
        var srt = "1\n00:00:10,000 --> 00:00:12,000\nEarly\n\n2\n00:01:00,000 --> 00:01:02,000\nLate\n\n";

        var clipped = SubtitleClipper.Clip(srt, 0, 30);

        Assert.Contains("Early", clipped);
        Assert.DoesNotContain("Late", clipped);
    }

    [Fact]
    public void Clip_NoRange_LeavesContentUntouched()
    {
        Assert.Same(Vtt, SubtitleClipper.Clip(Vtt, 0, null));
    }

    [Fact]
    public void Clip_KeepsCueSettingsAndCrLfLineEndings()
    {
        var vtt = "WEBVTT\r\n\r\n00:01:20.000 --> 00:01:25.000 align:start position:10%\r\nPositioned\r\n\r\n";

        var clipped = SubtitleClipper.Clip(vtt, 60, 300);

        Assert.Contains("00:00:20.000 --> 00:00:25.000 align:start position:10%\r\nPositioned\r\n", clipped);
    }

    [Theory]
    [InlineData("00:01:19.000", 79)]
    [InlineData("00:01:19,000", 79)]
    [InlineData("1:19.5", 79.5)]
    [InlineData("01:19", 79)]
    [InlineData("1:00:00.000", 3600)]
    [InlineData("1:19", 79)]
    public void TryParseTimestamp_AcceptsVttAndSrtTimes(string text, double expected)
    {
        Assert.True(SubtitleClipper.TryParseTimestamp(text, out var seconds));
        Assert.Equal(expected, seconds, 3);
    }

    [Theory]
    [InlineData("")]
    [InlineData("79")]
    [InlineData("1:2:3:4")]
    [InlineData("aa:bb")]
    public void TryParseTimestamp_RejectsInvalidTimes(string text)
    {
        Assert.False(SubtitleClipper.TryParseTimestamp(text, out _));
    }

    [Fact]
    public void ClipFile_RewritesSubtitleOnDisk()
    {
        var path = Path.Combine(Path.GetTempPath(), "subtitle-clip-test-" + Guid.NewGuid().ToString("N") + ".vtt");
        try
        {
            File.WriteAllText(path, Vtt);

            Assert.True(SubtitleClipper.ClipFile(path, 79, 240));
            var text = File.ReadAllText(path);
            Assert.Contains("00:00:11.000 --> 00:00:16.500", text);
            Assert.DoesNotContain("after the clip", text);

            Assert.False(SubtitleClipper.ClipFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".vtt"), 79, 240));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
