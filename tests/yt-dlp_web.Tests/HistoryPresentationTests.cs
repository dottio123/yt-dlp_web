namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class HistoryPresentationTests
{
    private static readonly DateTime Date1 = new(2026, 12, 5, 20, 16, 16);
    private static readonly DateTime Date2 = new(2026, 12, 6, 20, 16, 16);

    private static DownloadFileInfo File(string name, long size = 100) =>
        new(name, size, Date1, $"download/{name}");

    private static DownloadGroup Group(string title, string mainFile, long size = 100, DateTime? date = null, params string[] otherFiles)
    {
        var main = File(mainFile, size);
        var files = new List<DownloadFileInfo> { main };
        files.AddRange(otherFiles.Select(f => File(f)));
        return new DownloadGroup(title, "20261205_201616_5a3ebf16", date ?? Date1, size, main, files);
    }

    [Theory]
    [InlineData("Show_20261205_201616_5a3ebf16.mp4", new[] { "Video", "MP4" })]
    [InlineData("Song_20261205_201616_5a3ebf16.m4a", new[] { "Audio", "M4A" })]
    [InlineData("Show_20261205_201616_5a3ebf16.jpg", new[] { "Image", "JPG" })]
    [InlineData("Show_20261205_201616_5a3ebf16.en.vtt", new[] { "Subtitles", "VTT", "en" })]
    [InlineData("Show_20261205_201616_5a3ebf16.en-US.srt", new[] { "Subtitles", "SRT", "en-US" })]
    [InlineData("Show_20261205_201616_5a3ebf16.vtt", new[] { "Subtitles", "VTT" })]
    [InlineData("notes.txt", new[] { "File", "TXT" })]
    [InlineData("noext", new[] { "File" })]
    public void FileBadges_CleanTypeAndLanguage(string fileName, string[] expected)
    {
        Assert.Equal(expected, HistoryPresentation.FileBadges(fileName));
        Assert.DoesNotContain("20261205_201616_5a3ebf16", HistoryPresentation.FileLabel(fileName));
    }

    [Theory]
    [InlineData("My Video_20261210_194321_586c034a.mp4", "My Video")]
    [InlineData("Show_20261205_201616_5a3ebf16.en.vtt", "Show")]
    [InlineData("sample-5s.mp4", "sample-5s.mp4")]
    [InlineData("downloads/clip_20261210_194321_586c034a.mp4", "clip")]
    public void CleanTitle_StripsTheJobToken(string fileName, string expected)
    {
        Assert.Equal(expected, HistoryPresentation.CleanTitle(fileName));
        Assert.DoesNotContain("20261210_194321_586c034a", HistoryPresentation.CleanTitle(fileName));
    }

    [Fact]
    public void CleanTitle_NeverEmptyOrTokened()
    {
        Assert.Equal("", HistoryPresentation.CleanTitle(null));
        Assert.Equal("Video \u00b7 MP4", HistoryPresentation.CleanTitle("20261210_194321_586c034a.mp4"));
    }

    [Fact]
    public void DetailLine_PlayableNotYetProbed_ShowsCheckingDetails()
    {
        var g = Group("Show", "Show_20261205_201616_5a3ebf16.mp4");

        Assert.Equal("Checking details\u2026", HistoryPresentation.DetailLine(g, null, probeCompleted: false));
    }

    [Fact]
    public void DetailLine_PlayableProbeFinishedWithoutDetails_ShowsCleanLabel()
    {
        var g = Group("Show", "Show_20261205_201616_5a3ebf16.mp4");

        Assert.Equal("Video \u00b7 MP4", HistoryPresentation.DetailLine(g, null, probeCompleted: true));
    }

    [Fact]
    public void DetailLine_NonPlayableMain_ShowsCleanLabelWithoutProbing()
    {
        var g = Group("Show", "Show_20261205_201616_5a3ebf16.en.vtt");

        Assert.Equal("Subtitles \u00b7 VTT \u00b7 en", HistoryPresentation.DetailLine(g, null, probeCompleted: false));
    }

    [Fact]
    public void DetailLine_WithDetails_ShowsDetails()
    {
        var g = Group("Show", "Show_20261205_201616_5a3ebf16.mp4");

        Assert.Equal("1:01:01 \u00b7 1080p \u00b7 MP4", HistoryPresentation.DetailLine(g, "1:01:01 \u00b7 1080p \u00b7 MP4", probeCompleted: false));
    }

    [Fact]
    public void Filter_SearchMatchesTitleAndFileNameCaseInsensitively()
    {
        var groups = new[]
        {
            Group("Show", "Show_20261205_201616_5a3ebf16.mp4"),
            Group("Song", "Song_20261205_201616_5a3ebf16.mp3"),
        };

        Assert.Equal(new[] { "Show" }, HistoryPresentation.Filter(groups, "show", "All", "Newest").Select(g => g.Title));
        Assert.Equal(new[] { "Song" }, HistoryPresentation.Filter(groups, "MP3", "All", "Newest").Select(g => g.Title));
        Assert.Empty(HistoryPresentation.Filter(groups, "nope", "All", "Newest"));
        Assert.Equal(2, HistoryPresentation.Filter(groups, "  ", "All", "Newest").Count);
    }

    [Fact]
    public void Filter_TypeAndSort()
    {
        var groups = new[]
        {
            Group("Bravo", "Bravo_20261205_201616_5a3ebf16.mp4", size: 200, date: Date2),
            Group("alpha", "alpha_20261205_201616_5a3ebf16.mp3", size: 900, date: Date1),
        };

        Assert.Equal(new[] { "Bravo" }, HistoryPresentation.Filter(groups, "", "Video", "Newest").Select(g => g.Title));
        Assert.Equal(new[] { "Bravo", "alpha" }, HistoryPresentation.Filter(groups, "", "All", "Newest").Select(g => g.Title));
        Assert.Equal(new[] { "alpha", "Bravo" }, HistoryPresentation.Filter(groups, "", "All", "Oldest").Select(g => g.Title));
        Assert.Equal(new[] { "alpha", "Bravo" }, HistoryPresentation.Filter(groups, "", "All", "Largest").Select(g => g.Title));
        Assert.Equal(new[] { "alpha", "Bravo" }, HistoryPresentation.Filter(groups, "", "All", "Name").Select(g => g.Title));
    }

    [Theory]
    [InlineData("Show_20261205_201616_5a3ebf16.f137.mp4", "f137")]
    [InlineData("Show_20261205_201616_5a3ebf16.mp4", null)]
    [InlineData("Show_20261205_201616_5a3ebf16.en.vtt", null)]
    [InlineData("Song_20261205_201616_5a3ebf16.mp3", null)]
    public void FormatDiscriminator_ReadsFormatIdSegment(string fileName, string? expected)
    {
        Assert.Equal(expected, HistoryPresentation.FormatDiscriminator(fileName));
    }

    [Fact]
    public void FileBadges_GroupCollision_KeepsTokenFreeDiscriminator()
    {
        var groupFileNames = new[]
        {
            "Show_20261205_201616_5a3ebf16.mp4",
            "Show_20261205_201616_5a3ebf16.f137.mp4",
        };

        var plainBadges = HistoryPresentation.FileBadges(groupFileNames[0], groupFileNames);
        var f137Badges = HistoryPresentation.FileBadges(groupFileNames[1], groupFileNames);
        var plainLabel = HistoryPresentation.FileLabel(groupFileNames[0], groupFileNames);
        var f137Label = HistoryPresentation.FileLabel(groupFileNames[1], groupFileNames);

        Assert.Equal(new[] { "Video", "MP4" }, plainBadges);
        Assert.Equal(new[] { "Video", "MP4", "f137" }, f137Badges);
        Assert.NotEqual(plainLabel, f137Label);
        Assert.DoesNotContain("20261205_201616_5a3ebf16", f137Label);
    }

    [Fact]
    public void FileBadges_GroupCollision_TwoFormatIdsStayDistinct()
    {
        var groupFileNames = new[]
        {
            "Show_20261205_201616_5a3ebf16.f137.mp4",
            "Show_20261205_201616_5a3ebf16.f136.mp4",
        };

        Assert.Equal("Video \u00b7 MP4 \u00b7 f137", HistoryPresentation.FileLabel(groupFileNames[0], groupFileNames));
        Assert.Equal("Video \u00b7 MP4 \u00b7 f136", HistoryPresentation.FileLabel(groupFileNames[1], groupFileNames));
    }

    [Fact]
    public void FileBadges_GroupNoCollision_Unchanged()
    {
        var groupFileNames = new[] { "Show_20261205_201616_5a3ebf16.mp4" };

        Assert.Equal(new[] { "Video", "MP4" }, HistoryPresentation.FileBadges(groupFileNames[0], groupFileNames));
    }

    [Fact]
    public void FilterStatusMessage_OnlyZeroMatchesAnnounces()
    {
        Assert.Equal("No downloads match your filters", HistoryPresentation.FilterStatusMessage(0));
        Assert.Equal(string.Empty, HistoryPresentation.FilterStatusMessage(1));
        Assert.Equal(string.Empty, HistoryPresentation.FilterStatusMessage(5));
    }

    [Fact]
    public void StatusRegionMessage_DeleteStatusWinsAndEmptyHistorySilent()
    {
        Assert.Equal("Deleted \"Show\".", HistoryPresentation.StatusRegionMessage("Deleted \"Show\".", 0, hasDownloads: true));
        Assert.Equal("No downloads match your filters", HistoryPresentation.StatusRegionMessage(null, 0, hasDownloads: true));
        Assert.Equal(string.Empty, HistoryPresentation.StatusRegionMessage(null, 0, hasDownloads: false));
        Assert.Equal(string.Empty, HistoryPresentation.StatusRegionMessage(null, 3, hasDownloads: true));
        Assert.Equal(string.Empty, HistoryPresentation.StatusRegionMessage(string.Empty, 3, hasDownloads: true));
    }

    [Fact]
    public void DeleteGroupConfirm_UsesTitleAndFileCountWithoutTokenedNames()
    {
        var g = Group("My Show", "MyShow_20261205_201616_5a3ebf16.mp4", otherFiles: new[] { "MyShow_20261205_201616_5a3ebf16.en.vtt" });

        var (title, message) = HistoryPresentation.DeleteGroupConfirm(g);

        Assert.Equal("Delete download?", title);
        Assert.Equal("Delete \"My Show\" and its 2 files? This can't be undone.", message);
        Assert.DoesNotContain("20261205_201616_5a3ebf16", message);
    }

    [Fact]
    public void DeleteGroupConfirm_SingleFileSingular()
    {
        var g = Group("Solo", "Solo_20261205_201616_5a3ebf16.mp4");

        Assert.Equal("Delete \"Solo\" and its 1 file? This can't be undone.", HistoryPresentation.DeleteGroupConfirm(g).Message);
    }

    [Fact]
    public void DeleteFileConfirm_UsesCleanLabelWithoutTokenedNames()
    {
        var names = new[] { "Show_20261205_201616_5a3ebf16.mp4", "Show_20261205_201616_5a3ebf16.en.vtt" };

        var (title, message) = HistoryPresentation.DeleteFileConfirm("Show", names[1], names);

        Assert.Equal("Delete file?", title);
        Assert.Equal("Delete the Subtitles \u00b7 VTT \u00b7 en file from \"Show\"? This can't be undone.", message);
        Assert.DoesNotContain("20261205_201616_5a3ebf16", message);
    }

    [Theory]
    [InlineData(1, 1, "Delete 1 download (1 file)? This can't be undone.")]
    [InlineData(2, 5, "Delete 2 downloads (5 files)? This can't be undone.")]
    public void DeleteSelectedConfirm_Counts(int downloads, int files, string expected)
    {
        var (title, message) = HistoryPresentation.DeleteSelectedConfirm(downloads, files);

        Assert.Equal("Delete selected downloads?", title);
        Assert.Equal(expected, message);
    }

    [Theory]
    [InlineData(1, 2, "Delete the download (2 files)? This can't be undone.")]
    [InlineData(4, 9, "Delete all 4 downloads (9 files)? This can't be undone.")]
    public void DeleteAllConfirm_Counts(int downloads, int files, string expected)
    {
        var (title, message) = HistoryPresentation.DeleteAllConfirm(downloads, files);

        Assert.Equal("Delete all downloads?", title);
        Assert.Equal(expected, message);
    }

    [Fact]
    public void DeletedMessages_CleanWording()
    {
        var names = new[] { "Show_20261205_201616_5a3ebf16.f137.mp4", "Show_20261205_201616_5a3ebf16.mp4" };

        Assert.Equal("Deleted \"Show\".", HistoryPresentation.DeletedGroupMessage("Show"));
        Assert.Equal("Deleted the Video \u00b7 MP4 \u00b7 f137 file from \"Show\".",
            HistoryPresentation.DeletedFileMessage("Show", names[0], names));
        Assert.Equal("Deleted 1 download (1 file).", HistoryPresentation.DeletedSelectedMessage(1, 1));
        Assert.Equal("Deleted 3 downloads (7 files).", HistoryPresentation.DeletedSelectedMessage(3, 7));
        Assert.Equal("Deleted the download (2 files).", HistoryPresentation.DeletedAllMessage(1, 2));
        Assert.Equal("Deleted all 3 downloads (7 files).", HistoryPresentation.DeletedAllMessage(3, 7));
        Assert.DoesNotContain("20261205_201616_5a3ebf16",
            HistoryPresentation.DeletedFileMessage("Show", names[0], names));
    }

    [Fact]
    public void ZipTokensFor_OnlyTokenedSelectedGroupsDistinct()
    {
        var tokened = new DownloadGroup("Show", "20261205_201616_5a3ebf16", Date1, 100,
            File("Show_20261205_201616_5a3ebf16.mp4"), new[] { File("Show_20261205_201616_5a3ebf16.mp4") });
        var untokened = new DownloadGroup("loose.mp4", null, Date1, 100,
            File("loose.mp4"), new[] { File("loose.mp4") });

        Assert.Equal(new[] { "20261205_201616_5a3ebf16" },
            HistoryPresentation.ZipTokensFor(new[] { tokened, untokened, tokened }));
        Assert.Empty(HistoryPresentation.ZipTokensFor(new[] { untokened }));
        Assert.Empty(HistoryPresentation.ZipTokensFor(Array.Empty<DownloadGroup>()));
    }

    [Fact]
    public void ZipLimitHint_OnlyOverCap()
    {
        Assert.Equal(string.Empty, HistoryPresentation.ZipLimitHint(0));
        Assert.Equal(string.Empty, HistoryPresentation.ZipLimitHint(DownloadZipHelper.MaxTokenCount));
        Assert.Equal($"Select at most {DownloadZipHelper.MaxTokenCount} downloads to zip",
            HistoryPresentation.ZipLimitHint(DownloadZipHelper.MaxTokenCount + 1));
    }
}
