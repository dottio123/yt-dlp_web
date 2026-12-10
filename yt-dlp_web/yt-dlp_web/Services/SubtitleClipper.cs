namespace yt_dlp_web.Services;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

public enum SubtitleClipOutcome
{
    /// <summary>Nothing to change: the range was empty or every cue already fit.</summary>
    Unchanged,

    /// <summary>The file was rewritten with clip-relative cue times.</summary>
    Clipped,

    /// <summary>The file could not be read or written; the original is untouched.</summary>
    Failed
}

// yt-dlp cuts the media with --download-sections but always downloads the subtitle track for
// the whole video. Embedded or sidecar subtitles therefore keep the full-video timeline: players
// report the original length (the clip "runs to the end of the video") and every cue after the
// cut is late. Clip() shifts the cues so the clip start becomes 0 and drops everything outside
// the requested range.
public static partial class SubtitleClipper
{
    // Valid WebVTT/SRT cue and inline word timestamps stay far below this; anything above it
    // would overflow TimeSpan and is dropped as garbage instead of failing the download.
    private const double MaxTimestampSeconds = 1_000_000_000;

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    // WebVTT inline word timestamps: "<00:01:20.640>" (YouTube auto-subs write these).
    [GeneratedRegex(@"<(?<time>\d{1,6}:\d{2}(?::\d{2})?[.,]\d{1,9})>", RegexOptions.CultureInvariant)]
    private static partial Regex InlineTimestampRegex();

    public static bool CanClip(string path)
    {
        var extension = Path.GetExtension(path);
        return string.Equals(extension, ".vtt", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(extension, ".srt", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Rewrites the cue timings of a WebVTT/SRT file in place. Never throws for bad content:
    /// an unreadable file or an absurd timestamp leaves the download alone.
    /// </summary>
    public static SubtitleClipOutcome ClipFile(string path, int start, int? end)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return SubtitleClipOutcome.Failed;
        }

        var hasBom = bytes.Length >= Utf8Bom.Length &&
            bytes[0] == Utf8Bom[0] && bytes[1] == Utf8Bom[1] && bytes[2] == Utf8Bom[2];
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var content = encoding.GetString(bytes, hasBom ? Utf8Bom.Length : 0, bytes.Length - (hasBom ? Utf8Bom.Length : 0));

        var clipped = Clip(content, start, end);
        if (string.Equals(clipped, content, StringComparison.Ordinal))
        {
            return SubtitleClipOutcome.Unchanged;
        }

        var encoded = encoding.GetBytes(clipped);
        byte[] output;
        if (hasBom)
        {
            output = new byte[Utf8Bom.Length + encoded.Length];
            Utf8Bom.CopyTo(output, 0);
            encoded.CopyTo(output, Utf8Bom.Length);
        }
        else
        {
            output = encoded;
        }

        try
        {
            File.WriteAllBytes(path, output);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return SubtitleClipOutcome.Failed;
        }

        return SubtitleClipOutcome.Clipped;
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

            if (RewriteTiming(block[timingIndex], clipStart, clipEnd, style) is not { } rewrite)
            {
                continue;
            }

            var lines = new List<string>(block) { [timingIndex] = rewrite.Timing };
            for (var i = timingIndex + 1; i < lines.Count; i++)
            {
                lines[i] = ShiftInlineTimestamps(lines[i], clipStart, rewrite.Start, rewrite.End);
            }

            kept.Add(string.Join(newline, lines));
        }

        var result = string.Join(newline + newline, kept);
        return content.EndsWith('\n') ? result + newline : result;
    }

    // Inline word timestamps belong to the cue's old timeline too; move them inside the shifted cue.
    private static string ShiftInlineTimestamps(string text, double clipStart, double newStart, double newEnd)
    {
        if (!text.Contains('<', StringComparison.Ordinal))
        {
            return text;
        }

        return InlineTimestampRegex().Replace(text, match =>
        {
            if (!TryParseTimestamp(match.Groups["time"].Value, out var seconds) || seconds > MaxTimestampSeconds)
            {
                return match.Value;
            }

            var shifted = Math.Clamp(seconds - clipStart, newStart, newEnd);
            if (newEnd - newStart > 0.002)
            {
                shifted = Math.Clamp(shifted, newStart + 0.001, newEnd - 0.001);
            }

            return $"<{FormatTimestamp(shifted, '.')}>";
        });
    }

    private static TimingRewrite? RewriteTiming(string line, double clipStart, double? clipEnd, char separator)
    {
        var arrowIndex = line.IndexOf("-->", StringComparison.Ordinal);
        if (arrowIndex < 0)
        {
            return null;
        }

        var leading = line[..(line.Length - line.TrimStart().Length)];
        var startText = line[leading.Length..arrowIndex].Trim();
        var rest = line[(arrowIndex + 3)..].TrimStart();
        var settingsIndex = rest.IndexOfAny([' ', '\t']);
        var endText = settingsIndex < 0 ? rest : rest[..settingsIndex];
        var settings = settingsIndex < 0 ? string.Empty : rest[settingsIndex..];

        if (!TryParseTimestamp(startText, out var cueStart) || !TryParseTimestamp(endText, out var cueEnd) ||
            cueStart > MaxTimestampSeconds || cueEnd > MaxTimestampSeconds)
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

        return new TimingRewrite(
            $"{leading}{FormatTimestamp(newStart, separator)} --> {FormatTimestamp(newEnd, separator)}{settings}",
            newStart,
            newEnd);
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
        var totalMilliseconds = (long)Math.Round(Math.Max(0, seconds) * 1000, MidpointRounding.AwayFromZero);
        var hours = totalMilliseconds / 3_600_000;
        var minutes = totalMilliseconds / 60_000 % 60;
        var secs = totalMilliseconds / 1000 % 60;
        var millis = totalMilliseconds % 1000;
        return hours.ToString("00", CultureInfo.InvariantCulture) + ":" +
            minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
            secs.ToString("00", CultureInfo.InvariantCulture) + separator +
            millis.ToString("000", CultureInfo.InvariantCulture);
    }

    private readonly record struct TimingRewrite(string Timing, double Start, double End);
}
