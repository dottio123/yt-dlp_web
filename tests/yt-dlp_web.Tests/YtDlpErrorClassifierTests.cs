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
    [InlineData("ERROR: Unable to download webpage: HTTP Error 404: Not Found (caused by <HTTPError 404: 'Not Found'>)", YtDlpErrorCategory.NotFound, "The page or video was not found (HTTP 404).", "Check the link, or try another video.")]
    [InlineData("HTTP 404", YtDlpErrorCategory.NotFound, "The page or video was not found (HTTP 404).", "Check the link, or try another video.")]
    [InlineData("HTTP Error 410: Gone", YtDlpErrorCategory.NotFound, "The page or video was not found (HTTP 410).", "Check the link, or try another video.")]
    [InlineData("HTTP 403", YtDlpErrorCategory.Forbidden, "The site refused access (HTTP 403).", "Try again later, check the link, or use cookies if sign-in is required.")]
    [InlineData("HTTP Error 403: Forbidden", YtDlpErrorCategory.Forbidden, "The site refused access (HTTP 403).", "Try again later, check the link, or use cookies if sign-in is required.")]
    [InlineData("HTTP Error 401: Unauthorized", YtDlpErrorCategory.Forbidden, "The site refused access (HTTP 401).", "Try again later, check the link, or use cookies if sign-in is required.")]
    [InlineData("HTTP 429", YtDlpErrorCategory.RateLimited, "The site is rate limiting this download (HTTP 429).", "Wait a bit and try again, or use cookies.")]
    [InlineData("HTTP Error 429: Too Many Requests", YtDlpErrorCategory.RateLimited, "The site is rate limiting this download (HTTP 429).", "Wait a bit and try again, or use cookies.")]
    [InlineData("Too Many Requests", YtDlpErrorCategory.RateLimited, "The site is rate limiting this download (HTTP 429).", "Wait a bit and try again, or use cookies.")]
    [InlineData("HTTP Error 400: Bad Request", YtDlpErrorCategory.HttpError, "The site returned an error (HTTP 400).", "Check the link and try again.")]
    [InlineData("HTTP Error 500: Internal Server Error", YtDlpErrorCategory.ServerError, "The site returned a server error (HTTP 500).", "Try again later; the site may be having problems.")]
    [InlineData("HTTP Error 502: Bad Gateway", YtDlpErrorCategory.ServerError, "The site returned a server error (HTTP 502).", "Try again later; the site may be having problems.")]
    [InlineData("HTTP 503 Service Unavailable", YtDlpErrorCategory.ServerError, "The site returned a server error (HTTP 503).", "Try again later; the site may be having problems.")]
    [InlineData("HTTP Error 504: Gateway Timeout", YtDlpErrorCategory.ServerError, "The site returned a server error (HTTP 504).", "Try again later; the site may be having problems.")]
    [InlineData("ERROR: Unable to download webpage: <urlopen error [Errno -2] Name or service not known>", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("Temporary failure in name resolution", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("Failed to resolve example.com", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("NameResolutionError: Failed to resolve host", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("Connection refused by peer", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("Max retries exceeded with url: Connection reset by peer", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("Network is unreachable", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("SSL certificate verify failed", YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.")]
    [InlineData("ReadTimeoutError: HTTPSConnectionPool timed out", YtDlpErrorCategory.Timeout, "The request timed out.", "Try again; the site may be slow or busy.")]
    [InlineData("Connection timed out after 10 seconds", YtDlpErrorCategory.Timeout, "The request timed out.", "Try again; the site may be slow or busy.")]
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

    [Fact]
    public void FatalErrorWinsOverEarlierWarningTimeout()
    {
        var output = string.Join('\n',
            "WARNING: The read operation timed out. Retrying (1/3)...",
            "ERROR: Unable to download webpage: HTTP Error 404: Not Found (caused by <HTTPError 404: 'Not Found'>)");

        var result = YtDlpErrorClassifier.Classify(output);

        Assert.Equal(YtDlpErrorCategory.NotFound, result.Category);
        Assert.Equal("The page or video was not found (HTTP 404).", result.Message);
    }

    [Fact]
    public void FatalErrorWinsOverEarlierWarningHttpRetry()
    {
        var output = string.Join('\n',
            "WARNING: [download] Got error: HTTP Error 503: Service Unavailable. Retrying fragment 1/3",
            "ERROR: unable to download video data: HTTP Error 403: Forbidden");

        var result = YtDlpErrorClassifier.Classify(output);

        Assert.Equal(YtDlpErrorCategory.Forbidden, result.Category);
        Assert.Equal("The site refused access (HTTP 403).", result.Message);
    }

    [Fact]
    public void LastErrorLineWins()
    {
        var output = string.Join('\n',
            "ERROR: Unable to download webpage: HTTP Error 404: Not Found",
            "ERROR: unable to download video data: HTTP Error 403: Forbidden");

        Assert.Equal(YtDlpErrorCategory.Forbidden, YtDlpErrorClassifier.Classify(output).Category);
    }

    [Fact]
    public void FallsBackToWholeOutputWhenNoFatalErrorClassifies()
    {
        var output = "WARNING: The read operation timed out. Retrying (1/3)...";

        Assert.Equal(YtDlpErrorCategory.Timeout, YtDlpErrorClassifier.Classify(output).Category);
    }

    [Fact]
    public void BareTimeoutWordWithoutTimedOutPhraseIsUnknown()
    {
        var result = YtDlpErrorClassifier.Classify("ERROR: something with timeout happened");

        Assert.Equal(YtDlpErrorCategory.Unknown, result.Category);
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
