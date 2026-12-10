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

        Assert.Equal("remove", options.SponsorBlockMode);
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
}
