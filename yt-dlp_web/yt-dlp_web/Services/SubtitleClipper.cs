namespace yt_dlp_web.Services;

using System.Globalization;

// yt-dlp cuts the media with --download-sections but always downloads the subtitle track for
// the whole video. Embedded or sidecar subtitles therefore keep the full-video timeline: players
// report the original length (the clip "runs to the end of the video") and every cue after the
// cut is late. Clip() shifts the cues so the clip start becomes 0 and drops everything outside
// the requested range.
public static class SubtitleClipper
{
    /// <summary>
    /// Rewrites the cue timings of a WebVTT/SRT file in place. Returns false when the file
    /// could not be read or written, or when nothing needed changing.
    /// </summary>
    public static bool ClipFile(string path, int start, int? end)
    {
        string content;
        try
        {
            content = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        var clipped = Clip(content, start, end);
        if (string.Equals(clipped, content, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            File.WriteAllText(path, clipped);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Shifts cue times by <paramref name="start"/> seconds and drops cues that fall outside
    /// the clip. A blank end means "to the end of the media".
    /// </summary>
    public static string Clip(string content, int start, int? end)
    {
        if (string.IsNullOrEmpty(content))
        {
            return content;
        }

        var clipStart = Math.Max(0, start);
        if (clipStart == 0 && end is null)
        {
            return content;
        }

        var newline = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var style = DetectStyle(content.Replace("\r\n", "\n").Split('\n'));
        var clipEnd = end is { } endSeconds ? Math.Max(clipStart, endSeconds) : (double?)null;

        // Work on blank-line separated blocks so a dropped cue also drops its text, its
        // identifier and its trailing separator.
        var blocks = new List<List<string>>();
        var current = new List<string>();
        foreach (var line in content.Replace("\r\n", "\n").Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                if (current.Count > 0)
                {
                    blocks.Add(current);
                    current = [];
                }

                continue;
            }

            current.Add(line);
        }

        if (current.Count > 0)
        {
            blocks.Add(current);
        }

        var kept = new List<string>(blocks.Count);
        foreach (var block in blocks)
        {
            var timingIndex = block.FindIndex(line => line.Contains("-->", StringComparison.Ordinal));
            if (timingIndex < 0)
            {
                kept.Add(string.Join(newline, block));
                continue;
            }

            if (RewriteTiming(block[timingIndex], clipStart, clipEnd, style) is not { } timing)
            {
                continue;
            }

            var lines = new List<string>(block) { [timingIndex] = timing };
            kept.Add(string.Join(newline, lines));
        }

        var result = string.Join(newline + newline, kept);
        return content.EndsWith('\n') ? result + newline : result;
    }

    private static string? RewriteTiming(string line, double clipStart, double? clipEnd, char separator)
    {
        var arrowIndex = line.IndexOf("-->", StringComparison.Ordinal);
        if (arrowIndex < 0)
        {
            return null;
        }

        var leading = line[..(line.Length - line.TrimStart().Length)];
        var startText = line[leading.Length..arrowIndex].Trim();
        var rest = line[(arrowIndex + 3)..].TrimStart();
        var settingsIndex = rest.IndexOf(' ');
        var endText = settingsIndex < 0 ? rest : rest[..settingsIndex];
        var settings = settingsIndex < 0 ? string.Empty : rest[settingsIndex..];

        if (!TryParseTimestamp(startText, out var cueStart) || !TryParseTimestamp(endText, out var cueEnd))
        {
            return null;
        }

        var reach = clipEnd ?? double.MaxValue;
        if (cueEnd <= clipStart || cueStart >= reach)
        {
            return null;
        }

        var newStart = Math.Max(0, cueStart - clipStart);
        var newEnd = Math.Min(cueEnd, reach) - clipStart;
        if (newEnd <= newStart)
        {
            return null;
        }

        return $"{leading}{FormatTimestamp(newStart, separator)} --> {FormatTimestamp(newEnd, separator)}{settings}";
    }

    // SRT separates milliseconds with a comma, WebVTT with a dot; keep whichever the file uses.
    private static char DetectStyle(IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            if (!line.Contains("-->", StringComparison.Ordinal))
            {
                continue;
            }

            var arrowIndex = line.IndexOf("-->", StringComparison.Ordinal);
            return line[..arrowIndex].Contains(',', StringComparison.Ordinal) ? ',' : '.';
        }

        return '.';
    }

    // Accepts "hh:mm:ss.mmm", "hh:mm:ss,mmm" and "mm:ss.mmm".
    public static bool TryParseTimestamp(string? text, out double seconds)
    {
        seconds = 0;
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var parts = value.Split(':');
        if (parts.Length is < 2 or > 3)
        {
            return false;
        }

        var lastPart = parts[^1];
        var fraction = 0d;
        var fractionIndex = lastPart.IndexOfAny(['.', ',']);
        if (fractionIndex >= 0)
        {
            var fractionText = lastPart[(fractionIndex + 1)..];
            if (fractionText.Length is 0 or > 9 || !fractionText.All(char.IsAsciiDigit))
            {
                return false;
            }

            fraction = int.Parse(fractionText, NumberStyles.None, CultureInfo.InvariantCulture) /
                Math.Pow(10, fractionText.Length);
            lastPart = lastPart[..fractionIndex];
        }

        double total = 0;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var field))
            {
                return false;
            }

            total = total * 60 + field;
        }

        if (!int.TryParse(lastPart, NumberStyles.None, CultureInfo.InvariantCulture, out var secondsField))
        {
            return false;
        }

        seconds = total * 60 + secondsField + fraction;
        return true;
    }

    private static string FormatTimestamp(double seconds, char separator)
    {
        var span = TimeSpan.FromSeconds(Math.Max(0, seconds));
        var milliseconds = (int)Math.Round(span.TotalMilliseconds) % 1000;
        var whole = TimeSpan.FromSeconds(Math.Floor(Math.Max(0, seconds)));
        return ((int)whole.TotalHours).ToString("00", CultureInfo.InvariantCulture) + ":" +
            whole.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
            whole.Seconds.ToString("00", CultureInfo.InvariantCulture) + separator +
            milliseconds.ToString("000", CultureInfo.InvariantCulture);
    }
}
