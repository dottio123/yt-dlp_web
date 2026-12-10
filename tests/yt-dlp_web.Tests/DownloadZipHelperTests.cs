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
        // Spaces are kept (ContentDispositionHeaderValue quotes the header value).
        Assert.Equal("My Show", DownloadZipHelper.SanitizeFileName("My Show"));
        Assert.Equal("Show.S01E01", DownloadZipHelper.SanitizeFileName("Show.S01E01"));
    }

    [Fact]
    public void SanitizeFileName_NonAsciiTitle_OSIndependent()
    {
        // Non-ASCII (é, 東京, emoji) and unsafe ASCII. Result must not depend on OS:
        // we use an explicit set, not Path.GetInvalidFileNameChars (Linux only has '/', '\0').
        var input = "Café \"live\" \\ 東京 🎵;";
        var result = DownloadZipHelper.SanitizeFileName(input);

        // Non-ASCII is preserved; unsafe ASCII replaced with '_'; spaces kept.
        Assert.Equal("Café _live_ _ 東京 🎵_", result);

        // No OS-dependent unsafe char survives on any OS (space is now allowed).
        foreach (var c in "<>:\"/\\|?*;")
            Assert.DoesNotContain(c, result);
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
        // Spaces are kept but trailing/leading ones are trimmed; whitespace-only -> empty.
        Assert.Equal(string.Empty, DownloadZipHelper.SanitizeFileName("   "));
    }

    [Fact]
    public void TryValidateTokens_AcceptsAndDedupes()
    {
        Assert.True(DownloadZipHelper.TryValidateTokens(
            new[] { "20261205_201616_5a3ebf16", "20261206_201616_5a3ebf17", "20261205_201616_5a3ebf16" },
            out var distinct));
        Assert.Equal(new[] { "20261205_201616_5a3ebf16", "20261206_201616_5a3ebf17" }, distinct);
    }

    [Fact]
    public void TryValidateTokens_RejectsEmptyNullOverCapAndTraversal()
    {
        Assert.False(DownloadZipHelper.TryValidateTokens(null, out _));
        Assert.False(DownloadZipHelper.TryValidateTokens(Array.Empty<string>(), out _));
        Assert.False(DownloadZipHelper.TryValidateTokens(new[] { "../secret" }, out _));
        Assert.False(DownloadZipHelper.TryValidateTokens(new[] { "..\\..\\secret" }, out _));
        Assert.False(DownloadZipHelper.TryValidateTokens(new[] { "20261205_201616_5a3ebf16", "nope" }, out _));

        var overCap = Enumerable.Range(0, DownloadZipHelper.MaxTokenCount + 1)
            .Select(i => $"20261205_201616_{i:x8}")
            .ToArray();
        Assert.False(DownloadZipHelper.TryValidateTokens(overCap, out _));
    }

    [Fact]
    public void TryFindGroups_AllOrNothing()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Show", "20261205_201616_5a3ebf16", "a.mp4"),
            Group("Other", "20261206_201616_5a3ebf17", "b.mp4"),
        };

        Assert.True(DownloadZipHelper.TryFindGroups(groups,
            new[] { "20261206_201616_5a3ebf17", "20261205_201616_5a3ebf16" }, out var found));
        Assert.Equal(new[] { "Other", "Show" }, found.Select(g => g.Title));

        Assert.False(DownloadZipHelper.TryFindGroups(groups,
            new[] { "20261205_201616_5a3ebf16", "00000000_000000_00000000" }, out var missing));
        Assert.Empty(missing);
    }

    [Fact]
    public void TryFindGroups_FirstGroupWinsForDuplicateToken()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Untokened", null, "u.mp4"),
            Group("First", "20261205_201616_5a3ebf16", "a.mp4"),
            Group("Second", "20261205_201616_5a3ebf16", "b.mp4"),
        };

        Assert.True(DownloadZipHelper.TryFindGroups(groups,
            new[] { "20261205_201616_5a3ebf16" }, out var found));
        Assert.Equal(new[] { "First" }, found.Select(g => g.Title));
    }

    [Fact]
    public void TryFindGroups_IgnoresUntokenedGroups()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Untokened", null, "u.mp4"),
            Group("Show", "20261205_201616_5a3ebf16", "a.mp4"),
        };

        // A missing token stays missing (all-or-nothing) even though an
        // untokened group exists, and a null token never matches one.
        Assert.False(DownloadZipHelper.TryFindGroups(groups,
            new[] { "00000000_000000_00000000" }, out var missing));
        Assert.Empty(missing);
        Assert.False(DownloadZipHelper.TryFindGroups(groups,
            new string[] { null! }, out var nullToken));
        Assert.Empty(nullToken);
    }

    [Fact]
    public void TryFindGroups_RepeatedTokenResolvesInRequestOrder()
    {
        var groups = new List<DownloadGroup>
        {
            Group("Show", "20261205_201616_5a3ebf16", "a.mp4"),
            Group("Other", "20261206_201616_5a3ebf17", "b.mp4"),
        };

        Assert.True(DownloadZipHelper.TryFindGroups(groups,
            new[]
            {
                "20261206_201616_5a3ebf17",
                "20261205_201616_5a3ebf16",
                "20261206_201616_5a3ebf17",
            }, out var found));
        Assert.Equal(new[] { "Other", "Show", "Other" }, found.Select(g => g.Title));
    }

    [Fact]
    public void ZipFileNames_TitleAndFallbacks()
    {
        Assert.Equal(("My Show.zip", "My Show.zip"),
            DownloadZipHelper.ZipFileNames("My Show", "20261205_201616_5a3ebf16"));
        // ASCII fallback underscores non-ASCII, UTF-8 name preserves it.
        Assert.Equal(("Caf_.zip", "Café.zip"), DownloadZipHelper.ZipFileNames("Café", null));
        // Empty/dangerous title falls back to the token (single group) or "downloads" (multi).
        Assert.Equal(("download_20261205_201616_5a3ebf16.zip", "download_20261205_201616_5a3ebf16.zip"),
            DownloadZipHelper.ZipFileNames("..", "20261205_201616_5a3ebf16"));
        Assert.Equal(("downloads.zip", "downloads.zip"), DownloadZipHelper.ZipFileNames(string.Empty, null));
    }

    [Fact]
    public void SanitizeFileName_ReplacesDelAscII127()
    {
        // DEL (0x7F) passes a c < 128 ASCII check but Kestrel rejects it in
        // headers (500); both sanitized names must have it replaced.
        Assert.Equal("a_b", DownloadZipHelper.SanitizeFileName("a\u007fb"));
        Assert.Equal(("a_b.zip", "a_b.zip"), DownloadZipHelper.ZipFileNames("a\u007fb", null));
    }

    [Fact]
    public void MaxRequestBodyBytes_Is16KiB()
    {
        Assert.Equal(16 * 1024, DownloadZipHelper.MaxRequestBodyBytes);
    }
}
