using System.Text;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class MediaPreviewTests
{
    [Fact]
    public void Parser_UsesValidVideoHeightsAndDropsUnsafeThumbnail()
    {
        const string json = """{"title":"t","channel":"c","duration":123,"thumbnail":"javascript:alert(1)","is_live":true,"formats":[{"vcodec":"avc1","height":720},{"vcodec":"vp9","height":720},{"vcodec":"none","height":1080},{"vcodec":null,"height":2160},{"vcodec":"av1","height":null},{"vcodec":"av1","height":0},{"height":4320}]}""";
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes(json));
        Assert.Equal([720], preview.Heights);
        Assert.Equal(720, preview.MaxHeight);
        Assert.True(preview.IsLive);
        Assert.Null(preview.Thumbnail);
        Assert.Equal("t", preview.Title);
        Assert.Equal(123, preview.Duration);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"formats\"")]
    public void Parser_HandlesMissingFieldsAndNonArrayFormats(string formats)
    {
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes("{\"formats\":" + formats + "}"));
        Assert.Empty(preview.Heights);
        Assert.Null(preview.Title);
        Assert.False(preview.IsLive);
    }

    [Fact]
    public void Parser_AcceptsHttpThumbnail()
    {
        var preview = MediaPreviewParser.Parse(Encoding.UTF8.GetBytes("{\"thumbnail\":\"https://example.com/t.jpg\"}"));
        Assert.Equal("https://example.com/t.jpg", preview.Thumbnail);
    }

    [Theory]
    [InlineData("1080", 720, false)]
    [InlineData("720", 720, true)]
    [InlineData("best", 240, true)]
    [InlineData("smallest", 240, true)]
    [InlineData("1080", null, true)]
    public void Quality_EnablesAndResolvesOptions(string option, int? max, bool enabled)
    {
        Assert.Equal(enabled, PreviewQuality.IsEnabled(option, max));
        Assert.Equal(enabled ? option : "best", PreviewQuality.Resolve(option, max));
    }
}
