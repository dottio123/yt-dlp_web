using System.Text.Json;
using Xunit;
using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public class DownloadOptionsStateTests
{
    private const string ClipHint =
        "Clips can't embed subtitles. They're saved as a separate .vtt file trimmed to the clip.";

    [Fact]
    public void Clipping_RenamesEmbedSubsAndAddsHintWithoutChangingTheChoice()
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = "1:00", ClipEnd = "2:00" };

        Assert.True(options.IsClipping);
        Assert.Equal("Subtitles (separate .vtt file)", options.EmbedSubsLabel);
        Assert.Equal(ClipHint, options.EmbedSubsHint);
        Assert.True(options.EmbedSubs);
    }

    [Theory]
    [InlineData("1:00", "")]
    [InlineData("", "2:00")]
    public void OpenEndedClip_AlsoCountsAsClipping(string start, string end)
    {
        var options = new DownloadOptionsState { ClipStart = start, ClipEnd = end };

        Assert.True(options.IsClipping);
        Assert.Equal("Subtitles (separate .vtt file)", options.EmbedSubsLabel);
    }

    [Fact]
    public void ClipOff_RestoresNormalLabelAndDropsHintButKeepsTheChoice()
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = "1:00", ClipEnd = "2:00" };
        options.ClipStart = string.Empty;
        options.ClipEnd = string.Empty;

        Assert.False(options.IsClipping);
        Assert.Equal("Subtitles", options.EmbedSubsLabel);
        Assert.Null(options.EmbedSubsHint);
        Assert.True(options.EmbedSubs);
    }

    [Fact]
    public void BlankClip_IsNotClipping()
    {
        var options = new DownloadOptionsState { ClipStart = " ", ClipEnd = "" };

        Assert.False(options.IsClipping);
        Assert.Equal("Subtitles", options.EmbedSubsLabel);
        Assert.Null(options.EmbedSubsHint);
    }

    [Fact]
    public void SavedUseCookies_RoundTripsAndMissingFieldStaysNull()
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = JsonSerializer.Serialize(new DownloadOptionsState { UseCookies = false }, web);

        Assert.Contains("\"useCookies\":false", json);
        Assert.False(JsonSerializer.Deserialize<DownloadOptionsState>(json, web)!.UseCookies);
        Assert.True(JsonSerializer.Deserialize<DownloadOptionsState>(
            "{\"useCookies\":true}", web)!.UseCookies);
        Assert.Null(JsonSerializer.Deserialize<DownloadOptionsState>("{}", web)!.UseCookies);
    }

    [Fact]
    public void SponsorCategoryClickWhileOff_SwitchesToRemoveAndKeepsChipState()
    {
        var options = new DownloadOptionsState();

        options.ToggleSponsorBlockCategory("intro", true);

        Assert.Equal("remove", options.SponsorBlockMode);
        Assert.Contains("intro", options.SponsorBlockCategories);
    }

    [Fact]
    public void SponsorCategoryUncheckWhileOff_SwitchesToRemoveAndKeepsChipState()
    {
        var options = new DownloadOptionsState();

        options.ToggleSponsorBlockCategory("sponsor", false);

        Assert.Equal("remove", options.SponsorBlockMode);
        Assert.DoesNotContain("sponsor", options.SponsorBlockCategories);
    }

    [Fact]
    public void SponsorCategoryClickWhileMark_KeepsMarkMode()
    {
        var options = new DownloadOptionsState { SponsorBlockMode = "mark" };

        options.ToggleSponsorBlockCategory("intro", true);

        Assert.Equal("mark", options.SponsorBlockMode);
        Assert.Contains("intro", options.SponsorBlockCategories);
    }

    [Fact]
    public void ExtractAudio_DisablesEmbedChaptersAndSubsOnly()
    {
        var options = new DownloadOptionsState { ExtractAudio = true };

        Assert.True(options.EmbedChaptersAndSubsDisabled);

        options.ExtractAudio = false;

        Assert.False(options.EmbedChaptersAndSubsDisabled);
    }

    [Fact]
    public void ExtractAudio_SendsNoEmbedChaptersOrSubsButKeepsRawChoices()
    {
        var options = new DownloadOptionsState { ExtractAudio = true, EmbedChapters = true, EmbedSubs = true };

        Assert.False(options.EffectiveEmbedChapters);
        Assert.False(options.EffectiveEmbedSubs);
        Assert.True(options.EmbedChapters);
        Assert.True(options.EmbedSubs);

        options.ExtractAudio = false;

        Assert.True(options.EffectiveEmbedChapters);
        Assert.True(options.EffectiveEmbedSubs);
    }

    [Fact]
    public void DirectPreview_UsesHostAndFileTypeFromUrl()
    {
        Assert.Equal("example.com · MP4",
            LinkPreviewText.HostAndFileType("https://example.com/media/sample-5s.mp4?x=1", "sample-5s.mp4"));
    }

    [Fact]
    public void DirectPreview_FallsBackToTitleExtensionAndHandlesMissingParts()
    {
        Assert.Equal("example.com · WEBM",
            LinkPreviewText.HostAndFileType("https://example.com/watch?v=1", "clip.webm"));
        Assert.Null(LinkPreviewText.HostAndFileType("https://example.com/watch?v=1", "watch"));
        Assert.Null(LinkPreviewText.HostAndFileType(null, null));
        Assert.Null(LinkPreviewText.HostAndFileType("", ""));
    }

    [Fact]
    public void DirectPreview_NonMediaLinks_ReturnNull()
    {
        Assert.Null(LinkPreviewText.HostAndFileType("https://example.com/watch?v=12", "Ep. 12 - Foo"));
        Assert.Null(LinkPreviewText.HostAndFileType("https://example.com/page.html", "page.html"));
        Assert.Null(LinkPreviewText.HostAndFileType("https://soundcloud.com/artist/track", "Artist - Track"));
    }

    [Fact]
    public void SavedOptions_DoNotStoreClipDerivedText()
    {
        var json = JsonSerializer.Serialize(
            new DownloadOptionsState { ClipStart = "1:00" },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("isClipping", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("embedSubsLabel", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("embedSubsHint", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CopyPersisted_InvalidAllowListedValues_FallBackToDefaults()
    {
        var saved = new DownloadOptionsState
        {
            AudioFormat = "ogg",
            SubLangs = "fr",
            Quality = "999",
            SponsorBlockMode = "bogus"
        };
        var options = new DownloadOptionsState();

        options.CopyPersistedValuesFrom(saved);

        Assert.Equal("mp3", options.AudioFormat);
        Assert.Equal("en", options.SubLangs);
        Assert.Equal("best", options.Quality);
        Assert.Equal("off", options.SponsorBlockMode);
    }

    [Fact]
    public void CopyPersisted_ValidValuesAndPlainFields_AreKept()
    {
        var saved = new DownloadOptionsState
        {
            ExtractAudio = true,
            AudioFormat = "m4a",
            DownloadSubs = true,
            SubLangs = "all",
            IncludeThumbnail = true,
            Quality = "720",
            PreferMp4 = true,
            EmbedMetadata = true,
            EmbedThumbnail = true,
            SponsorBlockMode = "mark",
            ShowOptions = true
        };
        var options = new DownloadOptionsState();

        options.CopyPersistedValuesFrom(saved);

        Assert.True(options.ExtractAudio);
        Assert.Equal("m4a", options.AudioFormat);
        Assert.True(options.DownloadSubs);
        Assert.Equal("all", options.SubLangs);
        Assert.True(options.IncludeThumbnail);
        Assert.Equal("720", options.Quality);
        Assert.True(options.PreferMp4);
        Assert.True(options.EmbedMetadata);
        Assert.True(options.EmbedThumbnail);
        Assert.Equal("mark", options.SponsorBlockMode);
        Assert.True(options.ShowOptions);
    }

    [Fact]
    public void CopyPersisted_NullFieldsFromOlderPayload_FallBackAndKeepCategories()
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var saved = JsonSerializer.Deserialize<DownloadOptionsState>(
            "{\"audioFormat\":null,\"subLangs\":null,\"quality\":null,\"sponsorBlockMode\":null,\"sponsorBlockCategories\":null}",
            web)!;
        var options = new DownloadOptionsState { SponsorBlockCategories = ["intro"] };

        options.CopyPersistedValuesFrom(saved);

        Assert.Equal("mp3", options.AudioFormat);
        Assert.Equal("en", options.SubLangs);
        Assert.Equal("best", options.Quality);
        Assert.Equal("off", options.SponsorBlockMode);
        Assert.Equal(["intro"], options.SponsorBlockCategories);
    }

    [Fact]
    public void CopyPersisted_UnknownCategories_AreFilteredKeepingSavedOrder()
    {
        var saved = new DownloadOptionsState
        {
            SponsorBlockCategories = ["filler", "bogus", "sponsor"]
        };
        var options = new DownloadOptionsState();

        options.CopyPersistedValuesFrom(saved);

        Assert.Equal(["filler", "sponsor"], options.SponsorBlockCategories);
    }

    [Fact]
    public void CopyPersisted_DoesNotCopyClipKeepRunningOrUseCookies()
    {
        var saved = new DownloadOptionsState
        {
            ClipStart = "1:00",
            ClipEnd = "2:00",
            KeepRunning = true,
            UseCookies = false
        };
        var options = new DownloadOptionsState
        {
            ClipStart = "9:00",
            KeepRunning = false,
            UseCookies = true
        };

        options.CopyPersistedValuesFrom(saved);

        Assert.Equal("9:00", options.ClipStart);
        Assert.Equal(string.Empty, options.ClipEnd);
        Assert.False(options.KeepRunning);
        Assert.True(options.UseCookies);
    }

    [Fact]
    public void ToPersistedState_UsesPassedQualityKeepRunningAndUseCookies()
    {
        var options = new DownloadOptionsState { Quality = "best", AudioFormat = "aac" };

        var persisted = options.ToPersistedState("720", keepRunning: true, useCookies: false);

        Assert.Equal("720", persisted.Quality);
        Assert.Equal("aac", persisted.AudioFormat);
        Assert.True(persisted.KeepRunning);
        Assert.False(persisted.UseCookies);
    }

    [Fact]
    public void ToPersistedState_CategoriesUseCanonicalOrderWithoutUnknownsOrDuplicates()
    {
        var options = new DownloadOptionsState
        {
            SponsorBlockCategories = ["music_offtopic", "bogus", "sponsor", "sponsor"]
        };

        var persisted = options.ToPersistedState("best", keepRunning: false, useCookies: null);

        Assert.Equal(["sponsor", "music_offtopic"], persisted.SponsorBlockCategories);
    }

    [Fact]
    public void ToPersistedState_DoesNotPersistClipBounds()
    {
        var options = new DownloadOptionsState { ClipStart = "1:00", ClipEnd = "2:00" };

        var persisted = options.ToPersistedState("best", keepRunning: false, useCookies: null);

        Assert.Equal(string.Empty, persisted.ClipStart);
        Assert.Equal(string.Empty, persisted.ClipEnd);
        Assert.False(persisted.IsClipping);
    }
}
