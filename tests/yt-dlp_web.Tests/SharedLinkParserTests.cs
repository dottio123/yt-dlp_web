using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class SharedLinkParserTests
{
    [Fact]
    public void Extract_YouTubeShareText_ReturnsTheLink()
    {
        var link = SharedLinkParser.Extract(null, "Check this https://youtu.be/jNQXAC9IVRw?si=1 now");
        Assert.Equal("https://youtu.be/jNQXAC9IVRw?si=1", link);
    }

    [Fact]
    public void Extract_UrlParamWinsOverText()
    {
        var link = SharedLinkParser.Extract("https://youtu.be/from_url", "see https://youtu.be/from_text");
        Assert.Equal("https://youtu.be/from_url", link);
    }

    [Fact]
    public void Extract_UrlHasNoLink_FallsBackToText()
    {
        var link = SharedLinkParser.Extract("just some words", "see https://youtu.be/fallback-link");
        Assert.Equal("https://youtu.be/fallback-link", link);
    }

    [Fact]
    public void Extract_UrlTooLong_FallsBackToText()
    {
        var tooLong = new string('x', 2500);
        var link = SharedLinkParser.Extract(tooLong, "see https://youtu.be/fallback-link");
        Assert.Equal("https://youtu.be/fallback-link", link);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/x")]
    [InlineData("mailto:a@b.c")]
    public void Extract_RejectsNonHttpSchemes(string input)
    {
        Assert.Null(SharedLinkParser.Extract(null, input));
    }

    [Theory]
    [InlineData("See (https://youtu.be/x)")]
    [InlineData("See https://youtu.be/x!")]
    [InlineData("See https://youtu.be/x.")]
    public void Extract_TrimsTrailingPunctuation(string input)
    {
        Assert.Equal("https://youtu.be/x", SharedLinkParser.Extract(null, input));
    }

    [Fact]
    public void Extract_InputOverLimit_ReturnsNull()
    {
        var tooLong = new string('a', 2040);
        var input = "https://youtu.be/x " + tooLong;
        Assert.True(input.Length > 2048);
        Assert.Null(SharedLinkParser.Extract(null, input));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    public void Extract_NullOrWhitespace_ReturnsNull(string? url, string? text)
    {
        Assert.Null(SharedLinkParser.Extract(url, text));
    }

    [Fact]
    public void Extract_UrlOverLimit_Rejected()
    {
        var url = "https://" + new string('a', 2040) + ".com";
        Assert.True(url.Length > 2048);
        Assert.Null(SharedLinkParser.Extract(url, null));
    }

    [Fact]
    public void Extract_AtLimit_Accepted()
    {
        // 20 ("https://example.com/") + 2028 = 2048, not over the limit.
        var url = "https://example.com/" + new string('p', 2028);
        Assert.Equal(2048, url.Length);
        Assert.Equal(url, SharedLinkParser.Extract(url, null));
    }
}
