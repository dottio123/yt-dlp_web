using System.Text.RegularExpressions;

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
    OutdatedExtractor,
    NotFound,
    Forbidden,
    ServerError,
    HttpError,
    NetworkError,
    Timeout
}

public sealed record YtDlpErrorClassification(YtDlpErrorCategory Category, string Message, string? Hint);

public static class YtDlpErrorClassifier
{
    private static readonly Regex HttpStatus = new(
        @"\bHTTP(?:Error|\s+Error)?\s+(?<code>\d{3})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly string[] NetworkTerms =
    [
        "name or service not known", "temporary failure in name resolution", "nodename nor servname",
        "getaddrinfo failed", "failed to resolve", "could not resolve", "name resolution error",
        "nameresolutionerror", "socket.gaierror", "connection refused", "connection reset",
        "connection aborted", "connection error", "unable to connect", "failed to establish a new connection",
        "max retries exceeded", "network is unreachable", "no route to host", "<urlopen error",
        "urlopen error", "urlerror", "eof occurred in violation of protocol", "certificate verify failed",
        "sslerror", "ssl error"
    ];

    private static readonly string[] TimeoutTerms =
    [
        "timed out", "readtimeout", "connecttimeout", "timeouterror"
    ];

    public static YtDlpErrorClassification Classify(string? output, bool signInRequired = false)
    {
        if (signInRequired)
            return new(YtDlpErrorCategory.SignInRequired, "This video requires a YouTube sign-in.", "Upload your YouTube cookies under Options and try again.");
        if (string.IsNullOrEmpty(output)) return new(YtDlpErrorCategory.Unknown, "Download failed.", null);

        // Fatal ERROR lines first (last first); WARNING/retry lines in the whole output
        // must not outrank a different fatal ERROR. Fall back to the whole output.
        foreach (var line in ErrorLines(output))
        {
            var classified = ClassifyText(line);
            if (classified.Category != YtDlpErrorCategory.Unknown) return classified;
        }
        return ClassifyText(output);
    }

    private static IEnumerable<string> ErrorLines(string output) => output
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Select(value => value.Trim())
        .Where(value => value.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
        .Reverse();

    private static YtDlpErrorClassification ClassifyText(string output)
    {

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

        var http = HttpStatus.Match(output);
        if (http.Success && int.TryParse(http.Groups["code"].Value, out var code))
        {
            return code switch
            {
                404 or 410 => new(YtDlpErrorCategory.NotFound, $"The page or video was not found (HTTP {code}).", "Check the link, or try another video."),
                401 or 403 => new(YtDlpErrorCategory.Forbidden, $"The site refused access (HTTP {code}).", "Try again later, check the link, or use cookies if sign-in is required."),
                429 => new(YtDlpErrorCategory.RateLimited, "The site is rate limiting this download (HTTP 429).", "Wait a bit and try again, or use cookies."),
                >= 500 and <= 599 => new(YtDlpErrorCategory.ServerError, $"The site returned a server error (HTTP {code}).", "Try again later; the site may be having problems."),
                >= 400 and <= 499 => new(YtDlpErrorCategory.HttpError, $"The site returned an error (HTTP {code}).", "Check the link and try again."),
                _ => new(YtDlpErrorCategory.HttpError, $"The site returned an error (HTTP {code}).", "Check the link and try again.")
            };
        }

        if (new[] { "Too Many Requests" }.Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.RateLimited, "The site is rate limiting this download (HTTP 429).", "Wait a bit and try again, or use cookies.");

        if (TimeoutTerms.Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.Timeout, "The request timed out.", "Try again; the site may be slow or busy.");

        if (NetworkTerms.Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.NetworkError, "Could not reach the site.", "Check your connection and try again.");

        if (new[] { "please report this issue", "Unable to extract", "nsig extraction failed", "Signature extraction failed" }
            .Any(term => output.Contains(term, StringComparison.OrdinalIgnoreCase)))
            return new(YtDlpErrorCategory.OutdatedExtractor, "yt-dlp may be out of date.", "Update yt-dlp.");
        if (output.Contains("no file found", StringComparison.OrdinalIgnoreCase))
            return new(YtDlpErrorCategory.LiveStream, "Live streams can't be downloaded until they end.", "Try again after the stream ends.");

        return new(YtDlpErrorCategory.Unknown, "Download failed.", null);
    }
}

/// <summary>
/// Extracts a single user-safe error line from raw yt-dlp output. The result never
/// contains file-system paths, URLs with query strings, cookie material or paths,
/// browser ids, or per-job tokens: those spans are dropped, and a line that only
/// mentions cookies yields no detail at all. HTTP details are rebuilt from the
/// status code and a cleaned reason phrase only (e.g. "HTTP Error 404: Not Found").
/// </summary>
public static class YtDlpErrorDetails
{
    private static readonly Regex HttpStatus = new(
        @"\bHTTP(?:Error|\s+Error)?\s+(?<code>\d{3})(?:\s*:\s*(?<reason>[^\(\;\r\n]+))?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex Url = new(@"https?://\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex WindowsPath = new(@"[A-Za-z]:[\\/][^\s""']*", RegexOptions.CultureInvariant);
    private static readonly Regex UncPath = new(@"\\[^\s""']+", RegexOptions.CultureInvariant);
    private static readonly Regex UnixPath = new(@"/(?:[A-Za-z0-9._-]+/)+[A-Za-z0-9._-]*", RegexOptions.CultureInvariant);
    private static readonly Regex SlashToken = new(@"[^\s]*[/\\][^\s]*", RegexOptions.CultureInvariant);
    private static readonly Regex QuotedPath = new(@"'[^']*[/\\][^']*'", RegexOptions.CultureInvariant);
    private static readonly Regex DoubleQuotedPath = new(@"""[^""]*[/\\][^""]*""", RegexOptions.CultureInvariant);
    private static readonly Regex JobToken = new(@"(?<![0-9])\d{8}_\d{6}_[0-9a-f]{8}", RegexOptions.CultureInvariant);
    private static readonly Regex LongHex = new(@"\b[0-9a-fA-F]{32,}\b", RegexOptions.CultureInvariant);
    private static readonly Regex GuidToken = new(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", RegexOptions.CultureInvariant);
    private static readonly Regex BrowserIdAssignment = new(@"browser[-_ ]?id""?\s*[:=]\s*\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex ExtractorPrefix = new(@"^\[[^\]]+\]\s*(?:[A-Za-z0-9_-]{11}:\s*)?", RegexOptions.CultureInvariant);
    private static readonly Regex LeadingTag = new(@"^(?:ERROR|WARNING)\s*:\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<int, string> KnownReasons = new()
    {
        [400] = "Bad Request", [401] = "Unauthorized", [403] = "Forbidden", [404] = "Not Found",
        [410] = "Gone", [429] = "Too Many Requests", [500] = "Internal Server Error",
        [502] = "Bad Gateway", [503] = "Service Unavailable", [504] = "Gateway Timeout"
    };

    private const int MaxLength = 300;

    /// <summary>Last ERROR line, sanitized; or the last non-progress line if there is no ERROR line.</summary>
    public static string? ExtractDetail(string? output)
    {
        foreach (var line in CandidateLines(output, requireError: true))
        {
            var detail = SanitizeLine(line);
            if (detail != null) return detail;
        }
        foreach (var line in CandidateLines(output, requireError: false))
        {
            var detail = SanitizeLine(line);
            if (detail != null) return detail;
        }
        return null;
    }

    /// <summary>ERROR-line-only detail (last first), no fallback to progress/other lines.</summary>
    public static string? ExtractErrorDetail(string? output)
    {
        foreach (var line in CandidateLines(output, requireError: true))
        {
            var detail = SanitizeLine(line);
            if (detail != null) return detail;
        }
        return null;
    }

    /// <summary>HTTP-only detail rebuilt from code + cleaned reason. Safe even for cookie-backed output.</summary>
    public static string? ExtractHttpDetail(string? output)
    {
        if (string.IsNullOrWhiteSpace(output)) return null;
        // Fatal ERROR lines first (last first), so a WARNING/retry HTTP mention cannot win.
        foreach (var line in CandidateLines(output, requireError: true))
        {
            var match = HttpStatus.Match(line);
            if (match.Success) return FormatHttp(match);
        }
        // Fall back to the whole output; first mention is the canonical form before "(caused by ...)".
        var fallback = HttpStatus.Match(output);
        return fallback.Success ? FormatHttp(fallback) : null;
    }

    public static string? SanitizeLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        var text = line.Trim();

        var http = ExtractHttpDetail(text);
        if (http != null) return http;

        if (text.Contains("cookie", StringComparison.OrdinalIgnoreCase)) return null;

        text = LeadingTag.Replace(text, "", 1);
        text = ExtractorPrefix.Replace(text, "", 1);
        text = Url.Replace(text, " ");
        text = QuotedPath.Replace(text, " ");
        text = DoubleQuotedPath.Replace(text, " ");
        // Whole-token removal first, so a relative path leaves no segment behind.
        text = SlashToken.Replace(text, " ");
        text = BrowserIdAssignment.Replace(text, " ");
        text = WindowsPath.Replace(text, " ");
        text = UncPath.Replace(text, " ");
        text = UnixPath.Replace(text, " ");
        text = JobToken.Replace(text, " ");
        text = GuidToken.Replace(text, " ");
        text = LongHex.Replace(text, " ");
        text = Regex.Replace(text, @"\s+", " ").Trim(' ', ':', '-', '|');

        if (text.Length == 0) return null;
        if (text.Contains("cookie", StringComparison.OrdinalIgnoreCase)) return null;
        if (text.Contains('/') || text.Contains('\\')) return null;
        if (Url.IsMatch(text) || WindowsPath.IsMatch(text) || UnixPath.IsMatch(text)) return null;
        if (JobToken.IsMatch(text) || LongHex.IsMatch(text) || GuidToken.IsMatch(text)) return null;

        if (text.Length > MaxLength)
        {
            var cut = text.LastIndexOf(' ', MaxLength);
            text = (cut > 0 ? text[..cut] : text[..MaxLength]).TrimEnd(' ', ':', '-', '|');
        }
        return text.Length == 0 ? null : text;
    }

    private static IEnumerable<string> CandidateLines(string? output, bool requireError)
    {
        if (string.IsNullOrWhiteSpace(output)) yield break;
        var lines = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.Trim())
            .Where(value => value.Length > 0)
            .Where(value => !value.Contains("]:") || !value.Contains('%'))
            .Where(value => !value.StartsWith("[download]", StringComparison.OrdinalIgnoreCase))
            .ToList();
        IEnumerable<string> ordered = requireError
            ? lines.Where(value => value.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase)).Reverse()
            : ((IEnumerable<string>)lines).Reverse();
        foreach (var line in ordered) yield return line;
    }

    private static string? FormatHttp(Match match)
    {
        if (!int.TryParse(match.Groups["code"].Value, out var code)) return null;
        var reason = match.Groups["reason"].Success ? CleanReason(match.Groups["reason"].Value) : "";
        if (reason.Length == 0 && KnownReasons.TryGetValue(code, out var known)) reason = known;
        return reason.Length == 0 ? $"HTTP Error {code}" : $"HTTP Error {code}: {reason}";
    }

    private static string CleanReason(string reason)
    {
        // Stop at the parenthetical cause yt-dlp appends, then keep word characters only.
        var stop = reason.IndexOf(" (caused by", StringComparison.OrdinalIgnoreCase);
        if (stop >= 0) reason = reason[..stop];
        stop = reason.IndexOf(" caused by", StringComparison.OrdinalIgnoreCase);
        if (stop >= 0) reason = reason[..stop];
        reason = Url.Replace(reason, " ");
        reason = WindowsPath.Replace(reason, " ");
        reason = UnixPath.Replace(reason, " ");
        reason = JobToken.Replace(reason, " ");
        reason = LongHex.Replace(reason, " ");
        reason = Regex.Replace(reason, @"[^A-Za-z0-9 \-']", " ");
        reason = Regex.Replace(reason, @"\s+", " ").Trim();
        if (reason.Length > 60)
        {
            var cut = reason.LastIndexOf(' ', 60);
            reason = (cut > 0 ? reason[..cut] : reason[..60]).Trim();
        }
        return reason;
    }
}
