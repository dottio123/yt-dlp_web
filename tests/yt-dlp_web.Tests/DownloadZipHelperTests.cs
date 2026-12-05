namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class DownloadZipHelperTests
{
    private static DownloadGroup Group(string title, string? token, params string[] files) =>
        new(
            title,
            token,
            DateTime.Now,
            files.Length,
            new DownloadFileInfo(files.First(), 0, DateTime.Now, $"download/{files.First()}"),
            files.Select(f => new DownloadFileInfo(f, 0, DateTime.Now, $"download/{f}")).ToList());

    [Fact]
    public void IsValidToken_AcceptsValidToken()
    {
        Assert.True(DownloadZipHelper.IsValidToken("20261205_201616_5a3ebf16"));
        Assert.True(DownloadZipHelper.IsValidToken("20260101_000000_00000000"));
        Assert.True(DownloadZipHelper.IsValidToken("20261205_235959_abcdef01"));
    }

    [Fact]
    public void IsValidToken_RejectsInvalidTokens()
    {
        Assert.False(DownloadZipHelper.IsValidToken(null));
        Assert.False(DownloadZipHelper.IsValidToken(string.Empty));
        Assert.False(DownloadZipHelper.IsValidToken(".."));
        Assert.False(DownloadZipHelper.IsValidToken("x"));
        Assert.False(DownloadZipHelper.IsValidToken("%2e%2e"));
        Assert.False(DownloadZipHelper.IsValidToken("20261205_201616_5a3ebf16_extra"));
        Assert.False(DownloadZipHelper.IsValidToken("20261205_201616_5a3ebf1G")); // non-hex
        Assert.False(DownloadZipHelper.IsValidToken("20261205_201616_5A3EBF16")); // uppercase hex
        Assert.False(DownloadZipHelper.IsValidToken("20261205_20161_5a3ebf16"));   // short time
    }

    [Fact]
    public void FindGroup_ReturnsMatchingTokenedGroup()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Show", "20261205_201616_5a3ebf16", "a.mp4", "b.vtt"),
            Group("Other", null, "c.mp4"),
        };

        var found = DownloadZipHelper.FindGroup(groups, "20261205_201616_5a3ebf16");
        Assert.NotNull(found);
        Assert.Equal("Show", found!.Title);
    }

    [Fact]
    public void FindGroup_ReturnsNullForMissingOrUntokened()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Show", "20261205_201616_5a3ebf16", "a.mp4"),
            Group("random video.mp4", null, "random video.mp4"),
        };

        Assert.Null(DownloadZipHelper.FindGroup(groups, "00000000_000000_00000000"));
        Assert.Null(DownloadZipHelper.FindGroup(groups, "not-a-token"));
        Assert.Null(DownloadZipHelper.FindGroup(groups, "random video.mp4"));
    }

    [Fact]
    public void SanitizeFileName_KeepsSafeCharacters()
    {
        Assert.Equal("My Show", DownloadZipHelper.SanitizeFileName("My Show"));
        Assert.Equal("Show.S01E01", DownloadZipHelper.SanitizeFileName("Show.S01E01"));
    }

    [Fact]
    public void SanitizeFileName_ReplacesUnsafeCharacters()
    {
        Assert.Equal("a_b_c", DownloadZipHelper.SanitizeFileName("a/b/c"));
        Assert.Equal("title_", DownloadZipHelper.SanitizeFileName("title" + (char)7));
    }

    [Fact]
    public void SanitizeFileName_ReturnsEmptyForDangerousNames()
    {
        Assert.Equal(string.Empty, DownloadZipHelper.SanitizeFileName(string.Empty));
        Assert.Equal(string.Empty, DownloadZipHelper.SanitizeFileName("."));
        Assert.Equal(string.Empty, DownloadZipHelper.SanitizeFileName(".."));
        Assert.Equal(string.Empty, DownloadZipHelper.SanitizeFileName("   "));
    }
}
