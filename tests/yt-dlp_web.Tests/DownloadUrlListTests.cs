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
    [InlineData(true, false, "Enter", true)]
    [InlineData(false, true, "Enter", true)]
    [InlineData(true, true, "Enter", true)]
    [InlineData(false, false, "Enter", false)]
    [InlineData(true, false, "enter", false)]
    [InlineData(true, false, "a", false)]
    [InlineData(true, false, null, false)]
    public void DownloadShortcutIsCtrlOrCmdPlusEnter(bool ctrlKey, bool metaKey, string? key, bool expected)
    {
        Assert.Equal(expected, DownloadUrlList.IsDownloadShortcut(ctrlKey, metaKey, key));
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
}
