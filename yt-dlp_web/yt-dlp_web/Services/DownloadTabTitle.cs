namespace yt_dlp_web.Services;

/// <summary>
/// Builds the tab title while downloads run (DRH-226: <c>42% · YT-DLP Web</c>,
/// <c>3 downloading · 42% · YT-DLP Web</c>, <c>✓ Done · YT-DLP Web</c> /
/// <c>✕ Failed · YT-DLP Web</c>); the idle title is the normal page title. Notification
/// copy lives in <see cref="DownloadNotificationTracker"/>.
/// </summary>
public static class DownloadTabTitle
{
    public const string Brand = "YT-DLP Web";

    /// <summary>
    /// Tab title for a snapshot. While any job is queued or downloading, the percent is the
    /// average across jobs that are actually downloading and reporting a percent above zero;
    /// queued jobs count toward the active count but not the average. With nothing active, a non-null
    /// <paramref name="lastRunFailed"/> yields the end-state title until the tab is
    /// visible/focused again (the caller clears it then).
    /// </summary>
    public static string Title(IReadOnlyList<DownloadJobSnapshot> jobs, bool? lastRunFailed = null)
    {
        ArgumentNullException.ThrowIfNull(jobs);

        var active = jobs.Count(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading);
        if (active > 0)
        {
            var reporting = jobs
                .Where(job => job.State == DownloadJobState.Downloading && job.Progress is { Percent: > 0 })
                .Select(job => Math.Clamp(job.Progress!.Percent, 0, 100))
                .ToList();
            int? percent = reporting.Count == 0
                ? null
                : (int)Math.Round(reporting.Average(), MidpointRounding.AwayFromZero);

            return (active, percent) switch
            {
                (1, { } value) => $"{value}% · {Brand}",
                (> 1, { } value) => $"{active} downloading · {value}% · {Brand}",
                (1, _) => $"Downloading · {Brand}",
                var (count, _) => $"{count} downloading · {Brand}"
            };
        }

        return lastRunFailed switch
        {
            true => $"✕ Failed · {Brand}",
            false => $"✓ Done · {Brand}",
            null => $"{Brand} | Download"
        };
    }

    /// <summary>
    /// True when <paramref name="current"/> differs from the title last sent to the
    /// browser, so Home only interops on an actual change (progress rerenders ~1/s).
    /// </summary>
    public static bool HasChanged(string? lastSent, string current) =>
        !string.Equals(lastSent, current, StringComparison.Ordinal);
}
