using Xunit;
using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public class DownloadOptionsStateTests
{
    [Fact]
    public void Clipping_HidesAndDropsEmbedSubsButKeepsTheChoice()
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = "1:00", ClipEnd = "2:00" };

        Assert.True(options.IsClipping);
        Assert.False(options.EmbedSubsChecked);
        Assert.False(options.RequestsEmbedSubs(clipAllowed: true));

        options.ClipStart = string.Empty;
        options.ClipEnd = string.Empty;

        Assert.False(options.IsClipping);
        Assert.True(options.EmbedSubsChecked);
        Assert.True(options.RequestsEmbedSubs(clipAllowed: true));
        Assert.True(options.EmbedSubs);
    }

    [Theory]
    [InlineData("1:00", "")]
    [InlineData("", "2:00")]
    public void OpenEndedClip_AlsoCountsAsClipping(string start, string end)
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = start, ClipEnd = end };

        Assert.True(options.IsClipping);
        Assert.False(options.RequestsEmbedSubs(clipAllowed: true));
    }

    [Fact]
    public void NoClip_LeavesEmbedSubsAlone()
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = " ", ClipEnd = "" };

        Assert.False(options.IsClipping);
        Assert.True(options.EmbedSubsChecked);
        Assert.True(options.RequestsEmbedSubs(clipAllowed: true));
    }

    [Fact]
    public void ClipNotAllowed_MultiUrlKeepsEmbedSubsChoice()
    {
        var options = new DownloadOptionsState { EmbedSubs = true, ClipStart = "1:00", ClipEnd = "" };

        Assert.True(options.RequestsEmbedSubs(clipAllowed: false));
        Assert.True(options.EmbedSubs);
    }

    [Fact]
    public void EmbedSubsOff_StaysOffWhileClipping()
    {
        var options = new DownloadOptionsState { EmbedSubs = false, ClipStart = "1:00", ClipEnd = "2:00" };

        Assert.False(options.EmbedSubsChecked);
        Assert.False(options.RequestsEmbedSubs(clipAllowed: true));
    }
}
