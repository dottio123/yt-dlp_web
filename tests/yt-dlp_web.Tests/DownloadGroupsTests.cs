namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class DownloadGroupsTests
{
    private static DownloadFileInfo File(string name, long size = 100, DateTime? modified = null) =>
        new(name, size, modified ?? DateTime.Now, $"download/{name}");

    [Fact]
    public void Group_TokenedFile_SingleGroupWithTitleAndDate()
    {
        var files = new[] { File("Show_20261205_201616_5a3ebf16.mp4", 1000) };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        var g = groups[0];
        Assert.Equal("Show", g.Title);
        Assert.Equal("20261205_201616_5a3ebf16", g.Token);
        Assert.Equal(new DateTime(2026, 12, 5, 20, 16, 16, DateTimeKind.Utc).ToLocalTime(), g.Date);
        Assert.Equal(DateTimeKind.Local, g.Date.Kind);
        Assert.Equal(1000, g.TotalSize);
        Assert.Equal("Show_20261205_201616_5a3ebf16.mp4", g.MainFile.Name);
        Assert.Single(g.Files);
    }

    [Fact]
    public void Group_UntokenedFile_ItsOwnGroupTitledByFileName()
    {
        var modified = new DateTime(2026, 1, 1, 12, 0, 0);
        var files = new[] { File("random video.mp4", 500, modified) };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        var g = groups[0];
        Assert.Equal("random video.mp4", g.Title);
        Assert.Null(g.Token);
        Assert.Equal(modified, g.Date);
        Assert.Equal(500, g.TotalSize);
        Assert.Single(g.Files);
    }

    [Fact]
    public void Group_MultipleTokens_SeparateGroups()
    {
        var files = new[]
        {
            File("A_20261205_201616_5a3ebf16.mp4", 100),
            File("B_20261205_201700_6b4c3d2e.mkv", 200),
        };

        var groups = DownloadGroups.Group(files);

        Assert.Equal(2, groups.Count);
        Assert.Equal("A", groups[0].Title);
        Assert.Equal("B", groups[1].Title);
    }

    [Fact]
    public void Group_SameToken_VideoSubtitleThumbnail_OneGroup()
    {
        var files = new[]
        {
            File("Show_20261205_201616_5a3ebf16.mp4", 1000),
            File("Show_20261205_201616_5a3ebf16.en.vtt", 50),
            File("Show_20261205_201616_5a3ebf16.jpg", 80),
        };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        var g = groups[0];
        Assert.Equal("Show", g.Title);
        Assert.Equal("20261205_201616_5a3ebf16", g.Token);
        Assert.Equal(1130, g.TotalSize);
        Assert.Equal("Show_20261205_201616_5a3ebf16.mp4", g.MainFile.Name);
        Assert.Equal(3, g.Files.Count);
    }

    [Fact]
    public void Group_SubsOnly_MainFileIsNewestSubtitle()
    {
        var older = new DateTime(2026, 12, 5, 20, 16, 15);
        var newer = new DateTime(2026, 12, 5, 20, 16, 16);
        var files = new[]
        {
            File("Show_20261205_201616_5a3ebf16.en.vtt", 50, older),
            File("Show_20261205_201616_5a3ebf16.es.vtt", 60, newer),
        };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        Assert.Equal("Show_20261205_201616_5a3ebf16.es.vtt", groups[0].MainFile.Name);
        Assert.Equal(110, groups[0].TotalSize);
    }

    [Fact]
    public void Group_AudioOnly_MainFileIsAudio()
    {
        var files = new[]
        {
            File("Song_20261205_201616_5a3ebf16.mp3", 1500),
            File("Song_20261205_201616_5a3ebf16.jpg", 80),
        };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        Assert.Equal("Song", groups[0].Title);
        Assert.Equal("Song_20261205_201616_5a3ebf16.mp3", groups[0].MainFile.Name);
    }

    [Fact]
    public void Group_TitleWithUnderscoresAndDots_PreservesTitle()
    {
        var files = new[] { File("My.Show.S01E01_20261205_201616_5a3ebf16.mkv", 2000) };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        Assert.Equal("My.Show.S01E01", groups[0].Title);
        Assert.Equal("20261205_201616_5a3ebf16", groups[0].Token);
    }

    [Fact]
    public void Group_TitleContainingTokenLikePattern_UsesLastMatch()
    {
        var files = new[] { File("20261205_201616_5a3ebf16_Show_20261205_201616_5a3ebf16.mp4", 1000) };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        Assert.Equal("20261205_201616_5a3ebf16_Show", groups[0].Title);
        Assert.Equal("20261205_201616_5a3ebf16", groups[0].Token);
    }

    [Fact]
    public void Group_MultipleSubtitles_KeepsAllAndSortsByName()
    {
        var files = new[]
        {
            File("Show_20261205_201616_5a3ebf16.mp4", 1000),
            File("Show_20261205_201616_5a3ebf16.es.vtt", 50),
            File("Show_20261205_201616_5a3ebf16.en.vtt", 40),
            File("Show_20261205_201616_5a3ebf16.de.vtt", 45),
        };

        var groups = DownloadGroups.Group(files);

        Assert.Single(groups);
        var g = groups[0];
        Assert.Equal(4, g.Files.Count);
        // Files stay in input-list order within the group
        Assert.Equal("Show_20261205_201616_5a3ebf16.mp4", g.Files[0].Name);
        Assert.Equal("Show_20261205_201616_5a3ebf16.es.vtt", g.Files[1].Name);
        Assert.Equal("Show_20261205_201616_5a3ebf16.en.vtt", g.Files[2].Name);
        Assert.Equal("Show_20261205_201616_5a3ebf16.de.vtt", g.Files[3].Name);
    }
}
