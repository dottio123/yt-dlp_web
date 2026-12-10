namespace yt_dlp_web.Services;

using System.Globalization;
using System.Text.RegularExpressions;

public sealed class ProgressParser
{
    public const string Template =
        "download-progress:%(progress._percent_str)s|%(progress._total_bytes_str)s|%(progress._total_bytes_estimate_str)s|%(progress._speed_str)s|%(progress._eta_str)s";

    // Printed once by yt-dlp as soon as the media title is known, before the download starts.
    public const string TitleTemplate = "title-progress:%(info.title)s";
    private const string TitlePrefix = "title-progress:";
    private const int MaxTitleLength = 300;

    private static readonly Regex AnsiRegex = new(@"\x1B\[[^@-~]*[@-~]", RegexOptions.Compiled);
    private static readonly Regex ControlRegex = new(@"\p{Cc}", RegexOptions.Compiled);
    private const string Number = @"[0-9]{1,16}(?:\.[0-9]{1,8})?";
    private const string Size = "(" + Number + @") *(B|[KMGTPEZY]iB)";
    private static readonly Regex PercentRegex = new(@"\A(" + Number + @")%\z");
    private static readonly Regex SizeRegex = new(@"\A" + Size + @"\z");
    private static readonly Regex SpeedRegex = new(@"\A" + Size + @"/s\z");
    private static readonly Regex EtaRegex = new(@"\A(?:[0-9]{2,6}:)?[0-5][0-9]:[0-5][0-9]\z");

    private DateTime _lastStatsTime = DateTime.MinValue;
    private string? _stableSpeed;
    private string? _stableEta;
    private string? _title;
    private double _lastReportedPercent = -1;
    private DateTime _lastEmitTime = DateTime.MinValue;

    public DownloadProgressUpdate? Parse(string line, DateTime utcNow)
    {
        var update = ParseLine(line, utcNow);
        if (update is not null && _title is not null && update.Title is null) update.Title = _title;
        return update;
    }

    private DownloadProgressUpdate? ParseLine(string line, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;

        var clean = AnsiRegex.Replace(line, "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return null;

        if (clean.StartsWith(TitlePrefix, StringComparison.Ordinal))
        {
            var title = NormalizeTitle(clean[TitlePrefix.Length..]);
            if (title is null || string.Equals(title, _title, StringComparison.Ordinal)) return null;
            _title = title;
            return new DownloadProgressUpdate
            {
                Title = title,
                TitleOnly = true,
                IsIndeterminate = true
            };
        }

        if (clean.StartsWith("download-progress:", StringComparison.OrdinalIgnoreCase))
        {
            var rawParts = clean.Substring("download-progress:".Length).Split('|');
            if (rawParts.Length == 5)
            {
                var percentMatch = PercentRegex.Match(rawParts[0].Trim());
                if (percentMatch.Success &&
                    double.TryParse(percentMatch.Groups[1].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) &&
                    percent is >= 0 and <= 100)
                {
                    var total = CleanValue(rawParts[1], SizeRegex);
                    var estimate = CleanValue(rawParts[2], SizeRegex);
                    var effectiveTotal = total ?? estimate;

                    var speed = CleanValue(rawParts[3], SpeedRegex);
                    var eta = CleanValue(rawParts[4], EtaRegex);

                    // Smooth speed and ETA updates to ~1.2 second intervals to eliminate rapid fluttering
                    if (percent >= 100.0)
                    {
                        _stableEta = "00:00";
                    }
                    else if (_lastStatsTime == DateTime.MinValue || (utcNow - _lastStatsTime).TotalMilliseconds >= 1200 || _stableSpeed == null)
                    {
                        if (!string.IsNullOrEmpty(speed)) _stableSpeed = speed;
                        if (!string.IsNullOrEmpty(eta)) _stableEta = eta;
                        _lastStatsTime = utcNow;
                    }

                    string? downloadedSize = null;
                    if (!string.IsNullOrEmpty(effectiveTotal))
                    {
                        var m = SizeRegex.Match(effectiveTotal);
                        if (m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var tVal))
                        {
                            var downloadedVal = tVal * (percent / 100.0);
                            downloadedSize = downloadedVal.ToString("F1", CultureInfo.InvariantCulture) + " " + m.Groups[2].Value;
                        }
                    }

                    // Throttle progress dispatches to prevent UI thrashing while keeping bar animation smooth
                    bool shouldEmit = percent >= 100.0 ||
                                      _lastReportedPercent < 0 ||
                                      Math.Abs(percent - _lastReportedPercent) >= 0.2 ||
                                      (_lastEmitTime != DateTime.MinValue && (utcNow - _lastEmitTime).TotalMilliseconds >= 250);

                    if (shouldEmit)
                    {
                        _lastReportedPercent = percent;
                        _lastEmitTime = utcNow;

                        return new DownloadProgressUpdate
                        {
                            Percent = Math.Clamp(percent, 0.0, 100.0),
                            Speed = _stableSpeed,
                            Eta = _stableEta,
                            DownloadedSize = downloadedSize,
                            TotalSize = effectiveTotal,
                            StatusMessage = percent >= 100.0 ? "Download complete, processing..." : "Downloading media...",
                            IsIndeterminate = false
                        };
                    }

                    return null;
                }
            }
            return null;
        }

        // Stage transitions
        if (clean.StartsWith("[download]", StringComparison.OrdinalIgnoreCase))
        {
            if (clean.Contains("Destination:", StringComparison.OrdinalIgnoreCase))
            {
                return new DownloadProgressUpdate
                {
                    Percent = 10,
                    StatusMessage = "Starting media download...",
                    IsIndeterminate = false
                };
            }
            return null;
        }

        if (clean.StartsWith("[youtube]", StringComparison.OrdinalIgnoreCase) ||
            clean.Contains("Extracting URL", StringComparison.OrdinalIgnoreCase) ||
            clean.Contains("Downloading webpage", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 5,
                StatusMessage = "Fetching video information...",
                IsIndeterminate = false
            };
        }

        if (clean.StartsWith("[info]", StringComparison.OrdinalIgnoreCase) ||
            clean.Contains("Downloading 1 format", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 8,
                StatusMessage = "Retrieving media stream...",
                IsIndeterminate = false
            };
        }

        if (clean.StartsWith("[ExtractAudio]", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 92,
                StatusMessage = "Extracting audio track...",
                IsIndeterminate = false
            };
        }

        if (clean.StartsWith("[Merger]", StringComparison.OrdinalIgnoreCase) ||
            clean.Contains("Merging formats", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 95,
                StatusMessage = "Merging video and audio with FFmpeg...",
                IsIndeterminate = false
            };
        }

        if (clean.StartsWith("[Fixup", StringComparison.OrdinalIgnoreCase) ||
            clean.StartsWith("[VideoConvertor]", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 97,
                StatusMessage = "Finalizing media file...",
                IsIndeterminate = false
            };
        }

        if (clean.Contains("Writing video subtitles", StringComparison.OrdinalIgnoreCase) ||
            clean.Contains("Writing video thumbnail", StringComparison.OrdinalIgnoreCase))
        {
            return new DownloadProgressUpdate
            {
                Percent = 98,
                StatusMessage = "Saving subtitles & thumbnail...",
                IsIndeterminate = false
            };
        }

        return null;
    }

    private static string? NormalizeTitle(string raw)
    {
        var title = ControlRegex.Replace(AnsiRegex.Replace(raw, ""), " ").Trim();
        if (title.Length == 0) return null;
        return title.Length > MaxTitleLength ? title[..MaxTitleLength].TrimEnd() : title;
    }

    private static string? CleanValue(string raw, Regex pattern)
    {
        var trimmed = raw.Trim();
        return pattern.IsMatch(trimmed) ? trimmed : null;
    }
}
