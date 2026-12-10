using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public class DownloadSubmitFeedbackTests
{
    [Theory]
    [InlineData(0, "Added ✓")]
    [InlineData(1, "Added ✓")]
    [InlineData(2, "Added 2 ✓")]
    [InlineData(25, "Added 25 ✓")]
    public void LabelMatchesTheSubmittedCount(int submittedCount, string expected) =>
        Assert.Equal(expected, DownloadSubmitFeedback.Label(submittedCount));

    [Fact]
    public void ConfirmationLastsAboutTwoSeconds() =>
        Assert.Equal(TimeSpan.FromSeconds(2), DownloadSubmitFeedback.Duration);
}
