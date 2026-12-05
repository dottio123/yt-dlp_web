namespace yt_dlp_web.Services;

using System.Text.RegularExpressions;

public static partial class YtDlpArguments
{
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

    private static readonly IReadOnlyDictionary<string, string> QualityFormats = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["1080"] = "bv*[height<=1080]+ba/b[height<=1080]",
        ["720"] = "bv*[height<=720]+ba/b[height<=720]",
        ["480"] = "bv*[height<=480]+ba/b[height<=480]"
    };

    [GeneratedRegex(@"^[A-Za-z0-9_+/,.\[\]<>=*:!?-]{1,200}$")]
    private static partial Regex FormatRegex();

    public static string? Validate(DownloadRequest req, out Uri? uri)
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

        var subLangs = req.SubLangs == "all" ? "all" : "en.*";
        if (req.DownloadSubs || req.EmbedSubs)
        {
            args.Add("--write-subs");
            args.Add("--sub-langs");
            // "en" is a regex for yt-dlp, so match regional tracks such as en-US and en-GB too
            args.Add(subLangs);
        }

        if (req.EmbedMetadata) args.Add("--embed-metadata");
        if (req.EmbedChapters) args.Add("--embed-chapters");
        if (req.EmbedThumbnail)
        {
            args.Add("--embed-thumbnail");
            args.Add("--convert-thumbnails");
            args.Add("jpg");
        }
        if (req.EmbedSubs && subLangs == "en.*")
        {
            args.Add("--write-auto-subs");
        }
        if (req.EmbedSubs)
        {
            args.Add("--embed-subs");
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
            sort = sort is null ? "ext:mp4:m4a" : $"ext:mp4:m4a,{sort}";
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
        return $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..24];
    }

    public static string OutputTemplate(string downloadsPath, string jobToken)
    {
        return Path.Combine(downloadsPath, $"%(title).150B_{jobToken}.%(ext)s");
    }
}
