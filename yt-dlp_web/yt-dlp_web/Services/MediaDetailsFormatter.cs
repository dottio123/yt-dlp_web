namespace yt_dlp_web.Services;

using System.Globalization;
using System.Text.Json;

public static class MediaDetailsFormatter
{
    /// <summary>
    /// Parses ffprobe JSON output into <see cref="MediaDetails"/>. Returns null on bad/missing data.
    /// </summary>
    public static MediaDetails? Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        using var _ = doc;

        var duration = TryGetDuration(doc.RootElement);

        string? videoCodec = null;
        string? audioCodec = null;
        int? width = null;
        int? height = null;
        int? audioBitRateKbps = null;

        if (doc.RootElement.TryGetProperty("streams", out var streams) && streams.ValueKind == JsonValueKind.Array)
        {
            foreach (var stream in streams.EnumerateArray())
            {
                var codecType = GetString(stream, "codec_type");
                if (codecType is null)
                    continue;

                if (codecType == "video" && videoCodec is null)
                {
                    videoCodec = GetString(stream, "codec_name");
                    width = GetInt(stream, "width");
                    height = GetInt(stream, "height");
                }
                else if (codecType == "audio" && audioCodec is null)
                {
                    audioCodec = GetString(stream, "codec_name");
                    audioBitRateKbps = GetKbps(GetInt(stream, "bit_rate"));
                }
            }
        }

        return new MediaDetails(duration, width, height, videoCodec, audioCodec, audioBitRateKbps);
    }

    /// <summary>
    /// Formats media details for the History muted line. Images and subtitles are expected to be
    /// skipped by the caller (<see cref="MediaFileTypes.IsImage"/>, <see cref="MediaFileTypes.IsSubtitle"/>).
    /// </summary>
    public static string Format(MediaDetails details, string fileName)
    {
        var length = FormatLength(details.Duration);
        var container = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();

        if (IsAudioOnly(details))
        {
            var codec = FormatCodec(details.AudioCodec);
            var bitRate = details.AudioBitRateKbps is { } kbps ? $" {kbps} kbps" : "";
            return $"{length} · {container} · {codec}{bitRate}";
        }

        var resolution = details.Width is { } w && details.Height is { } h
            ? $"{Math.Min(w, h)}p"
            : string.Empty;
        var videoCodec = details.VideoCodec is { } vc ? FormatCodec(vc) : string.Empty;
        var audioCodec = details.AudioCodec is { } ac ? FormatCodec(ac) : string.Empty;
        var codecs = JoinSlash(videoCodec, audioCodec);

        return $"{length} · {resolution} · {container} · {codecs}";
    }

    private static bool IsAudioOnly(MediaDetails details) =>
        details.VideoCodec is null && details.Width is null && details.AudioCodec is not null;

    private static string? FormatCodec(string? codec)
    {
        if (string.IsNullOrEmpty(codec))
            return null;

        return codec switch
        {
            "h264" => "H.264",
            "hevc" => "H.265",
            "vp9" => "VP9",
            "av1" => "AV1",
            "aac" => "AAC",
            "opus" => "Opus",
            "mp3" => "MP3",
            "vorbis" => "Vorbis",
            "flac" => "FLAC",
            _ => codec.ToUpperInvariant()
        };
    }

    private static string FormatLength(TimeSpan? duration)
    {
        if (duration is null)
            return string.Empty;

        var totalSeconds = (int)duration.Value.TotalSeconds;
        var hours = totalSeconds / 3600;
        var minutes = (totalSeconds % 3600) / 60;
        var seconds = totalSeconds % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{seconds:00}"
            : $"{minutes}:{seconds:00}";
    }

    private static string JoinSlash(string? a, string? b)
    {
        if (string.IsNullOrEmpty(a)) return b ?? string.Empty;
        if (string.IsNullOrEmpty(b)) return a ?? string.Empty;
        return $"{a}/{b}";
    }

    private static string? GetString(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            return prop.GetString();
        return null;
    }

    private static int? GetInt(JsonElement element, string name)
    {
        if (element.TryGetProperty(name, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.Number)
                return prop.GetInt32();
            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var parsed))
                return parsed;
        }
        return null;
    }

    private static int? GetKbps(int? bitRate) => bitRate is { } b && b > 0 ? b / 1000 : null;

    private static TimeSpan? TryGetDuration(JsonElement root)
    {
        if (!root.TryGetProperty("format", out var format) || format.ValueKind != JsonValueKind.Object)
            return null;
        if (!format.TryGetProperty("duration", out var duration) || duration.ValueKind != JsonValueKind.String)
            return null;
        if (double.TryParse(duration.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var seconds))
            return TimeSpan.FromSeconds(seconds);
        return null;
    }
}
