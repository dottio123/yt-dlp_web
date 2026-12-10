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
