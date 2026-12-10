namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class DownloadOutputLocatorTests : IDisposable
{
    private readonly string _tempDir;

    public DownloadOutputLocatorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "yt-dlp_locator_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, true);
        }
    }

    [Fact]
    public void Find_IgnoresOtherJobsAndPartialFiles()
    {
        var f1 = Path.Combine(_tempDir, "A_tok1.mp4");
        var f2 = Path.Combine(_tempDir, "A_tok1.webp");
        var f3 = Path.Combine(_tempDir, "A_tok1.en.vtt");
        var f4 = Path.Combine(_tempDir, "A_tok1.f137.mp4.part");
        var f5 = Path.Combine(_tempDir, "B_tok2.mp4");
        var f6 = Path.Combine(_tempDir, "A_tok10.mp4");

        File.WriteAllText(f1, "video");
        File.WriteAllText(f2, "thumb");
        File.WriteAllText(f3, "sub");
        File.WriteAllText(f4, "partial");
        File.WriteAllText(f5, "other");
        File.WriteAllText(f6, "other10");

        File.SetLastWriteTimeUtc(f5, DateTime.UtcNow.AddMinutes(5)); // B_tok2 newest

        var located = DownloadOutputLocator.Find(_tempDir, "tok1");

        Assert.NotNull(located.MediaPath);
        Assert.EndsWith("A_tok1.mp4", located.MediaPath);

        Assert.NotNull(located.ThumbnailPath);
        Assert.EndsWith("A_tok1.webp", located.ThumbnailPath);

        Assert.Single(located.SubtitlePaths);
        Assert.EndsWith("A_tok1.en.vtt", located.SubtitlePaths[0]);
    }

    [Fact]
    public void Find_ReturnsNewestMediaAndThumbnailAndSortsSubtitlesByName()
    {
        var now = DateTime.UtcNow;
        var oldMedia = Path.Combine(_tempDir, "z_tokNew.mp4");
        var newMedia = Path.Combine(_tempDir, "a_tokNew.mkv");
        var oldThumb = Path.Combine(_tempDir, "z_tokNew.jpg");
        var newThumb = Path.Combine(_tempDir, "a_tokNew.webp");
        var partialNewest = Path.Combine(_tempDir, "p_tokNew.mp4.part");
        var subFr = Path.Combine(_tempDir, "m_tokNew.fr.vtt");
        var subEn = Path.Combine(_tempDir, "b_tokNew.en.vtt");
        var subDe = Path.Combine(_tempDir, "a_tokNew.de.srt");

        foreach (var file in new[] { oldMedia, newMedia, oldThumb, newThumb, partialNewest, subFr, subEn, subDe })
            File.WriteAllText(file, "x");

        File.SetLastWriteTimeUtc(oldMedia, now.AddMinutes(-10));
        File.SetLastWriteTimeUtc(newMedia, now);
        File.SetLastWriteTimeUtc(oldThumb, now.AddMinutes(-20));
        File.SetLastWriteTimeUtc(newThumb, now.AddMinutes(-1));
        File.SetLastWriteTimeUtc(partialNewest, now.AddMinutes(5));

        var located = DownloadOutputLocator.Find(_tempDir, "tokNew");

        Assert.Equal(newMedia, located.MediaPath);
        Assert.Equal(newThumb, located.ThumbnailPath);
        Assert.Equal(new[] { subDe, subEn, subFr }, located.SubtitlePaths);
    }

    [Fact]
    public void Find_MissingDirectory_ReturnsNullMedia()
    {
        var located = DownloadOutputLocator.Find(Path.Combine(_tempDir, "missing"), "tok1");
        Assert.Null(located.MediaPath);
        Assert.Null(located.ThumbnailPath);
        Assert.Empty(located.SubtitlePaths);
    }

    [Fact]
    public void Find_NoMatch_ReturnsNullMedia()
    {
        var located = DownloadOutputLocator.Find(_tempDir, "zzz");
        Assert.Null(located.MediaPath);
        Assert.Null(located.ThumbnailPath);
        Assert.Empty(located.SubtitlePaths);
    }
}
