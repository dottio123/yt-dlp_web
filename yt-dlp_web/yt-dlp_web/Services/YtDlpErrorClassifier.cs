namespace yt_dlp_web.Services;

public enum YtDlpErrorCategory
{
    Unknown,
    SignInRequired,
    UnsupportedUrl,
    Unavailable,
    Private,
    Removed,
    MembersOnly,
    RegionRestricted,
    LiveStream,
    RateLimited,
    OutdatedExtractor
}

public sealed record YtDlpErrorClassification(YtDlpErrorCategory Category, string Message, string? Hint);

public static class YtDlpErrorClassifier
{
    public static YtDlpErrorClassification Classify(string? output, bool signInRequired = false)
    {
        if (signInRequired)
            return new(YtDlpErrorCategory.SignInRequired, "This video requires a YouTube sign-in.", "Upload your YouTube cookies under Options and try again.");
        if (string.IsNullOrEmpty(output)) return new(YtDlpErrorCategory.Unknown, "Download failed.", null);

        if (output.Contains("Unsupported URL", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.UnsupportedUrl, "This site or link isn't supported by yt-dlp.", "Check the link.");
        if (output.Contains("Private video", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.Private, "This video is private.", "Check that you have access to it.");
        if (output.Contains("This video has been removed", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.Removed, "This video has been removed.", "Try another video.");
        if (output.Contains("members-only", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.MembersOnly, "This video is only available to channel members.", "Use an account with channel membership.");
        if (output.Contains("Video unavailable", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.Unavailable, "This video is unavailable.", "Try another video.");
        if (new[] { "not available in your country", "geo restricted", "geo-restricted" }
            .Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.RegionRestricted, "This video is blocked in your region.", "Try again from a supported region.");
        if (new[] { "HTTP 403", "HTTP Error 403", "HTTP 429", "HTTP Error 429", "Too Many Requests" }
            .Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.RateLimited, "The site is rate limiting or blocking this download.", "Try later or use cookies.");
        if (new[] { "please report this issue", "Unable to extract", "nsig extraction failed", "Signature extraction failed" }
            .Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.");
        if (output.Contains("no file found", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.LiveStream, "Live streams can't be downloaded until they end.", "Try again after the stream ends.");

        return new(YtDlpErrorCategory.Unknown, "Download failed.", null);
    }
}
