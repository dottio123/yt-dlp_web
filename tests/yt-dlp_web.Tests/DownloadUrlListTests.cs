using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public sealed class DownloadUrlListTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("   \r\n\t\n ", 0)]
    [InlineData("https://example.com/one", 1)]
    [InlineData("  https://example.com/one  \r\n\r\n https://example.com/two \n", 2)]
    public void ParseNormalizesLineBreaksWhitespaceAndBlankLines(string? value, int expected)
    {
        Assert.Equal(expected, DownloadUrlList.Parse(value).Count);
    }

    [Fact]
    public void AcceptsExactlyTwentyFiveLinks()
    {
        var text = string.Join("\r\n", Enumerable.Range(1, 25).Select(i => $"https://example.com/{i}"));

        Assert.Equal(25, DownloadUrlList.Parse(text).Count);
        Assert.Null(DownloadUrlList.Error(text));
    }

    [Fact]
    public void RejectsTwentySixLinksBeforeAdmission()
    {
        var text = string.Join('\n', Enumerable.Range(1, 26).Select(i => $"https://example.com/{i}"));

        Assert.Equal(26, DownloadUrlList.Parse(text).Count);
        Assert.Contains("at most 25", DownloadUrlList.Error(text));
    }

    [Fact]
    public void IdentifiesTheMalformedLine()
    {
        var error = DownloadUrlList.Error("https://example.com/one\nnot-a-url\nhttps://example.com/three");

        Assert.Equal("Line 2 isn't a valid http(s) link.", error);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("https://example.com/one", null)]
    [InlineData("  \nhttps://example.com/one\n\n", null)]
    [InlineData("https://example.com/one\nhttps://example.com/two", "2 of 25 links")]
    public void CountLabelShowsOnlyFromTwoLinks(string? value, string? expected)
    {
        Assert.Equal(expected, DownloadUrlList.CountLabel(value));
    }

    [Theory]
    [InlineData("", "https://example.com/one", "https://example.com/one")]
    [InlineData(null, "  https://example.com/one\nhttps://example.com/two  ", "https://example.com/one\nhttps://example.com/two")]
    [InlineData("https://example.com/one\n", "https://example.com/two", "https://example.com/one\nhttps://example.com/two")]
    [InlineData("https://example.com/one", null, "https://example.com/one")]
    [InlineData("https://example.com/one", "", "https://example.com/one")]
    public void MergePastedTextPutsClipboardOnItsOwnLine(string? current, string? pasted, string expected)
    {
        Assert.Equal(expected, DownloadUrlList.MergePastedText(current, pasted));
    }

    [Theory]
    [InlineData("ftp://example.com/v", false)]
    [InlineData("/relative", false)]
    [InlineData("https://example.com/v", true)]
    [InlineData("http://example.com/v", true)]
    public void OnlyHttpSchemesAreAccepted(string value, bool valid)
    {
        Assert.Equal(valid, DownloadUrlList.IsHttpUrl(value));
    }

    [Theory]
    [InlineData(null, 0, null, null)]
    [InlineData("", 0, null, null)]
    [InlineData("   \r\n\t\n ", 0, null, null)]
    [InlineData("https://example.com/one", 1, null, null)]
    [InlineData("https://example.com/one\nhttps://example.com/two", 2, "2 of 25 links", null)]
    [InlineData("https://example.com/one\nnot-a-url\nhttps://example.com/three", 3, "3 of 25 links", "Line 2 isn't a valid http(s) link.")]
    public void AnalyzeDerivesUrlsCountAndErrorTogether(string? value, int urlCount, string? countLabel, string? error)
    {
        var analysis = DownloadUrlList.Analyze(value);

        Assert.Equal(urlCount, analysis.Urls.Count);
        Assert.Equal(countLabel, analysis.CountLabel);
        Assert.Equal(error, analysis.Error);

        // The single derivation must match the string-based helpers it replaces.
        Assert.Equal(DownloadUrlList.CountLabel(value), analysis.CountLabel);
        Assert.Equal(DownloadUrlList.Error(value), analysis.Error);
        Assert.Equal(DownloadUrlList.Parse(value), analysis.Urls);
    }

    [Fact]
    public void AnalyzeOverLimitReportsCountErrorAndLabel()
    {
        var text = string.Join('\n', Enumerable.Range(1, 26).Select(i => $"https://example.com/{i}"));

        var analysis = DownloadUrlList.Analyze(text);

        Assert.Equal(26, analysis.Urls.Count);
        Assert.Equal("26 of 25 links", analysis.CountLabel);
        Assert.Contains("at most 25", analysis.Error);
    }

    [Fact]
    public void AnalyzeNormalizesWhitespaceAndBlankLines()
    {
        var analysis = DownloadUrlList.Analyze("  https://example.com/one  \r\n\r\n https://example.com/two \n");

        Assert.Equal(["https://example.com/one", "https://example.com/two"], analysis.Urls);
        Assert.Equal("2 of 25 links", analysis.CountLabel);
        Assert.Null(analysis.Error);
    }
}
