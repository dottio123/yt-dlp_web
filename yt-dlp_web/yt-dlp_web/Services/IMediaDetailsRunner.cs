namespace yt_dlp_web.Services;

/// <summary>
/// Runs ffprobe behind an abstraction so tests can fake the process call.
/// </summary>
public interface IMediaDetailsRunner
{
    /// <summary>
    /// Runs <paramref name="executable"/> with <paramref name="arguments"/> (built with
    /// <see cref="ProcessStartInfo.ArgumentList"/>) and returns stdout, or null on failure,
    /// timeout, or cancellation. The process tree is killed on timeout/cancellation.
    /// </summary>
    Task<string?> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken ct);
}
