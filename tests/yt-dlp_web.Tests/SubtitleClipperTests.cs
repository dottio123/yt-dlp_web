namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class SubtitleClipperTests
{
    // A raw string literal keeps the checkout's line endings (CRLF on Windows), so normalize
    // to LF for the assertions below; CRLF input has its own test.
    private static readonly string Vtt = """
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

        """.Replace("\r\n", "\n");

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

            Assert.Equal(SubtitleClipOutcome.Clipped, SubtitleClipper.ClipFile(path, 79, 240));
            var text = File.ReadAllText(path);
            Assert.Contains("00:00:11.000 --> 00:00:16.500", text);
            Assert.DoesNotContain("after the clip", text);

            Assert.Equal(SubtitleClipOutcome.Unchanged, SubtitleClipper.ClipFile(path, 0, null));
            Assert.Equal(SubtitleClipOutcome.Failed,
                SubtitleClipper.ClipFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".vtt"), 79, 240));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ClipFile_KeepsUtf8Bom()
    {
        var path = Path.Combine(Path.GetTempPath(), "subtitle-clip-bom-" + Guid.NewGuid().ToString("N") + ".vtt");
        try
        {
            var bom = new byte[] { 0xEF, 0xBB, 0xBF };
            File.WriteAllBytes(path, [.. bom, .. System.Text.Encoding.UTF8.GetBytes(Vtt)]);

            Assert.Equal(SubtitleClipOutcome.Clipped, SubtitleClipper.ClipFile(path, 79, 240));

            var bytes = File.ReadAllBytes(path);
            Assert.Equal(bom, bytes[..3]);
            Assert.Contains("00:00:11.000 --> 00:00:16.500", System.Text.Encoding.UTF8.GetString(bytes[3..]));
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A cue with an absurd timestamp must be dropped, never overflow and fail a finished download.
    [Fact]
    public void Clip_AbsurdCueTime_IsDroppedWithoutThrowing()
    {
        var vtt = "WEBVTT\n\n999999999:00:00.000 --> 999999999:10:00.000\nbroken\n\n00:01:30.000 --> 00:01:35.000\nok\n\n";

        var clipped = SubtitleClipper.Clip(vtt, 60, null);

        Assert.DoesNotContain("broken", clipped);
        Assert.Contains("00:00:30.000 --> 00:00:35.000\nok", clipped);
    }

    [Fact]
    public void Clip_AcceptsTabAfterEndTime()
    {
        var vtt = "WEBVTT\n\n00:01:20.000 --> 00:01:25.000\talign:start\nTabbed\n\n";

        var clipped = SubtitleClipper.Clip(vtt, 60, 300);

        Assert.Contains("00:00:20.000 --> 00:00:25.000\talign:start\nTabbed", clipped);
    }

    // YouTube auto-subs carry inline <00:01:20.640> word timestamps in whole-video time.
    [Fact]
    public void Clip_ShiftsInlineWordTimestamps()
    {
        var vtt = "WEBVTT\n\n00:01:20.000 --> 00:01:24.000\n<00:01:20.640><c>one</c><00:01:22.000><c>two</c>\n\n";

        var clipped = SubtitleClipper.Clip(vtt, 60, 300);

        Assert.Contains("00:00:20.000 --> 00:00:24.000\n<00:00:20.640><c>one</c><00:00:22.000><c>two</c>", clipped);
    }

    [Fact]
    public void Clip_ClampsInlineWordTimestampsInsideTheCue()
    {
        var vtt = "WEBVTT\n\n00:00:50.000 --> 00:01:20.000\n<00:00:55.000><c>early</c><00:01:30.000><c>late</c>\n\n";

        var clipped = SubtitleClipper.Clip(vtt, 60, 300);

        var timing = clipped.Split('\n').First(line => line.Contains("-->"));
        Assert.Equal("00:00:00.000 --> 00:00:20.000", timing);
        Assert.Contains("<00:00:00.001>", clipped);
        Assert.Contains("<00:00:19.999>", clipped);
    }

    [Fact]
    public void Clip_RoundsMillisecondsFromTotalMilliseconds()
    {
        var srt = "1\n00:00:01.9996 --> 00:00:05.000\nRounding\n\n";

        var clipped = SubtitleClipper.Clip(srt, 1, 300);

        Assert.Contains("00:00:01.000 --> 00:00:04.000", clipped);
    }

    [Theory]
    [InlineData("a.en.vtt", true)]
    [InlineData("a.srt", true)]
    [InlineData("a.ass", false)]
    [InlineData("a.lrc", false)]
    [InlineData("a.mp4", false)]
    public void CanClip_OnlyWebVttAndSrt(string path, bool expected)
    {
        Assert.Equal(expected, SubtitleClipper.CanClip(path));
    }
}
