using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class YtDlpErrorClassifierTests
{
    [Theory]
    [InlineData("uNsUpPoRtEd URL", YtDlpErrorCategory.UnsupportedUrl, "This site or link isn't supported by yt-dlp.", "Check the link.")]
    [InlineData("Video unavailable", YtDlpErrorCategory.Unavailable, "This video is unavailable.", "Try another video.")]
    [InlineData("Private video", YtDlpErrorCategory.Private, "This video is private.", "Check that you have access to it.")]
    [InlineData("This video has been removed", YtDlpErrorCategory.Removed, "This video has been removed.", "Try another video.")]
    [InlineData("members-only", YtDlpErrorCategory.MembersOnly, "This video is only available to channel members.", "Use an account with channel membership.")]
    [InlineData("not available in your country", YtDlpErrorCategory.RegionRestricted, "This video is blocked in your region.", "Try again from a supported region.")]
    [InlineData("geo restricted", YtDlpErrorCategory.RegionRestricted, "This video is blocked in your region.", "Try again from a supported region.")]
    [InlineData("geo-restricted", YtDlpErrorCategory.RegionRestricted, "This video is blocked in your region.", "Try again from a supported region.")]
    [InlineData("HTTP 403", YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.")]
    [InlineData("HTTP Error 403", YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.")]
    [InlineData("HTTP 429", YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.")]
    [InlineData("HTTP Error 429", YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.")]
    [InlineData("Too Many Requests", YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.")]
    [InlineData("please report this issue", YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.")]
    [InlineData("Unable to extract", YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.")]
    [InlineData("nsig extraction failed", YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.")]
    [InlineData("Signature extraction failed", YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.")]
    [InlineData("no file found", YtDlpErrorCategory.LiveStream, "Live streams can't be downloaded until they end.", "Try again after the stream ends.")]
    public void ClassifiesCommonFailures(string output, YtDlpErrorCategory category, string message, string? hint)
    {
        var result = YtDlpErrorClassifier.Classify(output);

        Assert.Equal(category, result.Category);
        Assert.Equal(message, result.Message);
        Assert.Equal(hint, result.Hint);
    }

    [Fact]
    public void UnknownFailureUsesGenericMessage()
    {
        var result = YtDlpErrorClassifier.Classify("some other yt-dlp error");

        Assert.Equal(YtDlpErrorCategory.Unknown, result.Category);
        Assert.Equal("Download failed.", result.Message);
        Assert.Null(result.Hint);
    }

    [Theory]
    [InlineData("ERROR: [youtube] abcdefghijk: Sign in to confirm you're not a bot.")]
    [InlineData("ERROR: [youtube] abcdefghijk: Sign in to confirm your age.")]
    [InlineData("ERROR: [youtube] abcdefghijk: Use --cookies-from-browser or --cookies for the authentication.")]
    public void SignInDiagnosticsUseExistingDownloadPredicate(string diagnostic)
    {
        Assert.True(DownloadService.IsSignInDiagnostic(diagnostic));

        var result = YtDlpErrorClassifier.Classify(diagnostic, DownloadService.IsSignInDiagnostic(diagnostic));

        Assert.Equal(YtDlpErrorCategory.SignInRequired, result.Category);
        Assert.Equal("This video requires a YouTube sign-in.", result.Message);
        Assert.Equal("Upload your YouTube cookies under Options and try again.", result.Hint);
    }
}
