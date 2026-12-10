namespace yt_dlp_web.Services;

using System.Globalization;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.Sockets;

public static partial class YtDlpArguments
{
    // Allow-list from docs/orchestration/designs/clip-sponsor-queue.md (Q6). The order is
    // also the order used for the --sponsorblock-* value, so output is deterministic.
    public static readonly IReadOnlyList<string> SponsorBlockCategoryOptions =
    [
        "sponsor",
        "selfpromo",
        "interaction",
        "intro",
        "outro",
        "preview",
        "filler",
        "music_offtopic"
    ];

    private static readonly IReadOnlySet<string> SponsorBlockCategorySet =
        new HashSet<string>(SponsorBlockCategoryOptions, StringComparer.Ordinal);

    public static bool IsSponsorBlockCategory(string? category) =>
        category is not null && SponsorBlockCategorySet.Contains(category);

    public static readonly IReadOnlySet<string> AudioFormats = new HashSet<string>(StringComparer.Ordinal)
    {
        "mp3",
        "m4a",
        "aac"
    };

    public static readonly IReadOnlySet<string> SubtitleLanguages = new HashSet<string>(StringComparer.Ordinal)
    {
        "en",
        "all"
    };

    // "English only" --sub-langs value: select every en* track, then remove
    // YouTube auto-translations. yt-dlp's orderedSet_from_options processes
    // entries in order, full-matching each as a case-insensitive regex; a
    // leading "-" removes already-selected matches. en.* alone also asked
    // for every auto-translated track (en-ar, en-de, ...), which YouTube
    // answered with HTTP 429s. The exclusion removes en-<language> (plus any
    // subtag suffix, e.g. en-de-DE, en-zh-Hans) for ISO 639-1 language codes
    // and YouTube-only translation codes (ceb, fil, hmn, iw, jw, yue), while
    // the lookahead protects en-orig, extractor tags such as Vimeo's
    // en-x-autogen, and major English regions whose code is also a language
    // code (ca, ie, sg, za, ng, my, mt, fj, tt, ug). Genuine regional tracks
    // whose code collides but is not listed there (e.g. en-NO) drop as
    // translations — the translation reading is far more common on YouTube.
    public const string EnglishSubLangs =
        "en.*,-en-(?!orig$|x-|ca$|ie$|sg$|za$|ng$|my$|mt$|fj$|tt$|ug$)" +
        "(aa|af|ak|am|an|ar|as|av|ay|az|ba|be|bg|bh|bi|bm|bn|bo|br|bs|ca|ce|ch|co|cr|cs|cu|cv|cy|" +
        "da|de|dv|dz|ee|el|en|eo|es|et|eu|fa|ff|fi|fj|fo|fr|fy|ga|gd|gl|gn|gu|gv|ha|he|hi|ho|hr|ht|hu|hy|hz|" +
        "ia|id|ie|ig|ii|ik|io|is|it|iu|ja|jv|ka|kg|ki|kj|kk|kl|km|kn|ko|kr|ks|ku|kv|kw|ky|" +
        "la|lb|lg|li|ln|lo|lt|lu|lv|mg|mh|mi|mk|ml|mn|mr|ms|mt|my|na|nb|nd|ne|ng|nl|nn|no|nr|nv|ny|" +
        "oc|oj|om|or|os|pa|pi|pl|ps|pt|qu|rm|rn|ro|ru|rw|sa|sc|sd|se|sg|sh|si|sk|sl|sm|sn|so|sq|sr|ss|st|su|sv|sw|" +
        "ta|te|tg|th|ti|tk|tl|tn|to|tr|ts|tt|ty|ug|uk|ur|uz|ve|vi|vo|wa|wo|xh|yi|yo|za|zh|zu|" +
        "ceb|fil|hmn|iw|jw|yue)(-.+)?";

    private static readonly IReadOnlyDictionary<string, string> QualityFormats = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["2160"] = "bv*[height<=2160]+ba/b[height<=2160]",
        ["1440"] = "bv*[height<=1440]+ba/b[height<=1440]",
        ["1080"] = "bv*[height<=1080]+ba/b[height<=1080]",
        ["720"] = "bv*[height<=720]+ba/b[height<=720]",
        ["480"] = "bv*[height<=480]+ba/b[height<=480]"
    };

    [GeneratedRegex(@"^[A-Za-z0-9_+/,.\[\]<>=*:!?-]{1,200}$")]
    private static partial Regex FormatRegex();

    public static string? Validate(DownloadRequest req, out Uri? uri, bool allowPrivateNetworkUrls = false)
    {
        uri = null;

        if (string.IsNullOrWhiteSpace(req.Url))
        {
            return "Missing url";
        }

        if (!Uri.TryCreate(req.Url, UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != "http" && parsedUri.Scheme != "https"))
        {
            return "Invalid url";
        }

        if (!allowPrivateNetworkUrls && IsPrivateNetworkAddress(parsedUri))
            return "Private network URLs are not allowed";

        if (req.AudioFormat != null && !AudioFormats.Contains(req.AudioFormat))
        {
            return "Unsupported audio format";
        }

        if (req.SubLangs != null && !SubtitleLanguages.Contains(req.SubLangs))
        {
            return "Unsupported subtitle language";
        }

        if (!string.IsNullOrEmpty(req.Format))
        {
            if (!string.IsNullOrEmpty(req.Quality))
            {
                return "Quality and format cannot be used together";
            }

            if (req.Format.StartsWith('-') || !FormatRegex().IsMatch(req.Format))
            {
                return "Invalid format";
            }
        }

        if (req.Quality != null && req.Quality != "best" && req.Quality != "smallest" && !QualityFormats.ContainsKey(req.Quality))
        {
            return "Unsupported quality";
        }

        if (ClipRange.Validate(req.ClipStart, req.ClipEnd) is { } clipError)
        {
            return clipError;
        }

        var sponsorMode = NormalizeSponsorBlockMode(req.SponsorBlockMode);
        if (sponsorMode is null)
        {
            return "Unsupported sponsor block mode";
        }

        if (req.SponsorBlockCategories is { } categories)
        {
            foreach (var category in categories)
            {
                if (!SponsorBlockCategorySet.Contains(category))
                {
                    return "Unsupported sponsor block category";
                }
            }

            if (sponsorMode != "off" && categories.Count == 0)
            {
                return "No sponsor block categories selected";
            }
        }
        else if (sponsorMode != "off")
        {
            return "No sponsor block categories selected";
        }

        uri = parsedUri;
        return null;
    }

    public static List<string> Build(DownloadRequest req, Uri uri, string outputTemplate, string? denoPath, string? cookiesPath = null)
    {
        var args = new List<string>
        {
            "--ignore-config",
            "--no-mtime",
            "--no-playlist",
            "--progress",
            "--newline",
            "--no-colors",
            "--encoding",
            "utf-8",
            "--progress-template",
            ProgressParser.Template,
            "-o",
            outputTemplate
        };

        if (req.ExtractAudio)
        {
            args.Add("-x");
            args.Add("--audio-format");
            args.Add(req.AudioFormat ?? "mp3");
        }

        var clip = ClipRange.Parse(req.ClipStart, req.ClipEnd);
        var subLangs = req.SubLangs == "all" ? "all" : EnglishSubLangs;
        if (req.DownloadSubs || req.EmbedSubs)
        {
            args.Add("--write-subs");
            args.Add("--sub-langs");
            args.Add(subLangs);
        }

        if (req.EmbedMetadata) args.Add("--embed-metadata");
        if (req.EmbedChapters && clip is null) args.Add("--embed-chapters");
        if (clip is not null)
        {
            // Chapter times describe the whole video and yt-dlp adds chapters for
            // --embed-metadata and --sponsorblock-mark too, so a clipped file must never carry
            // them (players then report the original length).
            args.Add("--no-embed-chapters");
        }
        if (req.EmbedThumbnail)
        {
            args.Add("--embed-thumbnail");
            args.Add("--convert-thumbnails");
            args.Add("jpg");
        }
        if (req.EmbedSubs && subLangs == EnglishSubLangs)
        {
            args.Add("--write-auto-subs");
        }
        if (req.EmbedSubs)
        {
            // yt-dlp never cuts the subtitle track to --download-sections, so an embedded
            // full-length track makes the clipped file report the whole video length. Clipped
            // downloads keep subtitles as sidecar files, which are cut by SubtitleClipper.
            if (clip is null)
            {
                args.Add("--embed-subs");
            }
        }

        if (req.IncludeThumbnail)
        {
            args.Add("--write-thumbnail");
        }

        string? sort = null;
        if (!string.IsNullOrWhiteSpace(req.Format))
        {
            args.Insert(0, "-f");
            args.Insert(1, req.Format);
        }
        else if (!req.ExtractAudio && req.Quality is { } quality)
        {
            if (QualityFormats.TryGetValue(quality, out var format))
            {
                args.InsertRange(0, ["-f", format]);
            }
            else if (quality == "smallest")
            {
                sort = "+size,+br,+res,+fps";
            }
        }

        if (!req.ExtractAudio && req.PreferMp4)
        {
            // YouTube serves 1440p/2160p only as VP9/AV1, so sorting on ext first would
            // silently fall back to 1080p; sort on resolution first for those heights.
            if (sort is null && req.Quality is "1440" or "2160")
            {
                sort = "res,ext:mp4:m4a";
            }
            else
            {
                sort = sort is null ? "ext:mp4:m4a" : $"ext:mp4:m4a,{sort}";
            }
            args.Add("--merge-output-format");
            args.Add("mp4");
        }

        if (sort is not null)
        {
            args.InsertRange(0, ["-S", sort]);
        }

        // yt-dlp only enables Deno by default; the container ships Node.js instead
        args.Insert(0, "--js-runtimes");
        args.Insert(1, string.IsNullOrWhiteSpace(denoPath) ? "node" : $"deno:{denoPath}");

        if (clip is not null)
        {
            args.Add("--download-sections");
            args.Add(clip.DownloadSection);
            args.Add("--force-keyframes-at-cuts");
        }

        var sponsorMode = NormalizeSponsorBlockMode(req.SponsorBlockMode);
        if (sponsorMode is null)
        {
            throw new ArgumentException("Unsupported sponsor block mode", nameof(req));
        }

        if (sponsorMode != "off")
        {
            var categories = SponsorBlockCategoryList(req);
            if (categories.Length == 0)
            {
                throw new ArgumentException("No sponsor block categories selected", nameof(req));
            }

            args.Add(sponsorMode == "remove" ? "--sponsorblock-remove" : "--sponsorblock-mark");
            args.Add(categories);
        }

        args.Add("--match-filter");
        args.Add("!is_live");

        if (cookiesPath != null)
        {
            args.Add("--cookies");
            args.Add(cookiesPath);
        }

        args.Add("--");
        args.Add(uri.AbsoluteUri);

        return args;
    }

    public static List<string> BuildPreview(Uri uri, string? denoPath, string? cookiesPath = null)
    {
        if (uri.Scheme is not ("http" or "https")) throw new ArgumentException("Invalid url", nameof(uri));
        var args = new List<string> { "--ignore-config", "--dump-single-json", "--no-playlist", "--skip-download", "--no-warnings", "--no-colors", "--js-runtimes", string.IsNullOrWhiteSpace(denoPath) ? "node" : $"deno:{denoPath}" };
        if (cookiesPath is not null) args.AddRange(["--cookies", cookiesPath]);
        args.AddRange(["--", uri.AbsoluteUri]);
        return args;
    }

    public static string NewJobToken()
    {
        return $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..24];
    }

    public static bool IsPrivateNetworkAddress(Uri uri)
    {
        var host = uri.IdnHost.TrimEnd('.');
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("internal", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!IPAddress.TryParse(host, out var address))
        {
            try
            {
                return Dns.GetHostAddresses(host).Any(IsPrivateNetworkAddress);
            }
            catch (Exception ex) when (ex is SocketException or ArgumentException)
            {
                return false;
            }
        }

        return IsPrivateNetworkAddress(address);
    }

    private static bool IsPrivateNetworkAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.IsIPv6LinkLocal)
            return true;

        var bytes = address.GetAddressBytes();
        return address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
            ? bytes[0] == 0 || bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 || bytes[0] == 169 && bytes[1] == 254
            : address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 && (bytes[0] & 0xfe) == 0xfc;
    }

    public static string? ClipSuffix(DownloadRequest req) =>
        ClipRange.Parse(req.ClipStart, req.ClipEnd)?.Suffix;

    internal static string? NormalizeSponsorBlockMode(string? mode)
    {
        var value = mode?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(value))
        {
            return "off";
        }

        return value is "off" or "remove" or "mark" ? value : null;
    }

    private static string SponsorBlockCategoryList(DownloadRequest req)
    {
        if (req.SponsorBlockCategories is not { } categories)
        {
            return string.Empty;
        }

        var requested = new HashSet<string>(StringComparer.Ordinal);
        foreach (var category in categories)
        {
            if (!SponsorBlockCategorySet.Contains(category))
            {
                throw new ArgumentException("Unsupported sponsor block category", nameof(req));
            }

            requested.Add(category);
        }

        return string.Join(",", SponsorBlockCategoryOptions.Where(requested.Contains));
    }

    public static string OutputTemplate(string downloadsPath, string jobToken, string? clipSuffix = null)
    {
        return Path.Combine(downloadsPath, $"%(title).150B{clipSuffix}_{jobToken}.%(ext)s");
    }
}

// One validated clip range: start seconds plus an optional end (null means "inf" in
// yt-dlp, i.e. to the end of the media).
public sealed class ClipRange
{
    private ClipRange(int start, int? end)
    {
        Start = start;
        End = end;
    }

    public int Start { get; }
    public int? End { get; }

    public string DownloadSection =>
        $"*{Start.ToString(CultureInfo.InvariantCulture)}-{(End is { } end ? end.ToString(CultureInfo.InvariantCulture) : "inf")}";

    public string Suffix =>
        $" (clip {Format(Start)}-{(End is { } end ? Format(end) : "end")})";

    public static ClipRange? Parse(string? startText, string? endText)
    {
        if (TryParse(startText, endText, out var range, out var error))
        {
            return range;
        }

        throw new ArgumentException(error ?? "Invalid clip range", nameof(startText));
    }

    public static string? Validate(string? startText, string? endText) =>
        TryParse(startText, endText, out _, out var error) ? null : error;

    public static bool TryParse(string? startText, string? endText, out ClipRange? range, out string? error)
    {
        range = null;
        error = null;

        var hasStart = !string.IsNullOrWhiteSpace(startText);
        var hasEnd = !string.IsNullOrWhiteSpace(endText);
        if (!hasStart && !hasEnd)
        {
            return true;
        }

        var start = 0;
        if (hasStart && !TryParseTime(startText, out start))
        {
            error = "Invalid clip start time";
            return false;
        }

        int? end = null;
        if (hasEnd)
        {
            if (!TryParseTime(endText, out var endValue))
            {
                error = "Invalid clip end time";
                return false;
            }

            end = endValue;
        }

        if (end is { } endSeconds && start >= endSeconds)
        {
            error = "Clip end must be after clip start";
            return false;
        }

        range = new ClipRange(start, end);
        return true;
    }

    // Accepts plain seconds ("90"), m:ss ("1:30") and h:mm:ss ("0:01:30").
    // Blank input is handled by the caller (blank start = 0, blank end = inf).
    public static bool TryParseTime(string? text, out int seconds)
    {
        seconds = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Trim().Split(':');
        if (parts.Length is < 1 or > 3)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length is 0 or > 6 || !part.All(char.IsAsciiDigit))
            {
                return false;
            }
        }

        // A minute or second field must stay below 60; only the leading field may grow.
        for (var index = 1; index < parts.Length; index++)
        {
            if (!int.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out var field) || field >= 60)
            {
                return false;
            }
        }

        long total = 0;
        foreach (var part in parts)
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var field))
            {
                return false;
            }

            total = total * 60 + field;
            if (total > int.MaxValue)
            {
                return false;
            }
        }

        seconds = (int)total;
        return true;
    }

    private static string Format(int seconds)
    {
        var hours = seconds / 3600;
        var minutes = seconds % 3600 / 60;
        var remaining = seconds % 60;
        if (hours > 0)
        {
            return $"{hours}h{minutes:00}m{remaining:00}s";
        }

        return minutes > 0
            ? $"{minutes}m{remaining:00}s"
            : $"{remaining}s";
    }
}
