namespace yt_dlp_web.Services;

/// <summary>
/// Media details probed from a downloaded file via ffprobe.
/// </summary>
public sealed record MediaDetails(
    TimeSpan? Duration,
    int? Width,
    int? Height,
    string? VideoCodec,
    string? AudioCodec,
    int? AudioBitRateKbps);

public interface IMediaDetailsService
{
    /// <summary>
    /// Probes <paramref name="fullPath"/> with ffprobe and returns details, or null when
    /// unavailable. Results are cached keyed by path + size + last-write UTC.
    /// </summary>
    Task<MediaDetails?> GetAsync(string fullPath, CancellationToken ct);
}
