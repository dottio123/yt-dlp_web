namespace yt_dlp_web.Services;

/// <summary>
/// Builds the texts that never leave the browser tab: the tab title while downloads run
/// (DRH-226: <c>42% · YT-DLP Web</c>, <c>3 downloading · 42% · YT-DLP Web</c>,
/// <c>✓ Done · YT-DLP Web</c> / <c>✕ Failed · YT-DLP Web</c>) and the browser
/// notification copy. Notification names come from <see cref="DownloadJobDisplay.Title"/>,
/// so a finished file contributes its file name only, never a full path.
/// </summary>
public static class DownloadTabTitle
{
    public const string Brand = "YT-DLP Web";

    /// <summary>The normal tab title (matches the Home page <c>PageTitle</c>).</summary>
    public const string DefaultTitle = Brand + " | Download";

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
            null => DefaultTitle
        };
    }

    /// <summary>One-line batch outcome, e.g. <c>5 finished, 1 failed</c>.</summary>
    public static string BatchSummary(int finished, int failed, int cancelled = 0)
    {
        var parts = new List<string>();
        if (finished > 0) parts.Add($"{finished} finished");
        if (failed > 0) parts.Add($"{failed} failed");
        if (cancelled > 0) parts.Add($"{cancelled} cancelled");
        return parts.Count == 0 ? "No downloads finished" : string.Join(", ", parts);
    }

    /// <summary>Single-download notification: the name as title, the outcome as body.</summary>
    public static (string Title, string Body) SingleNotification(string? name, DownloadJobState state)
    {
        var title = string.IsNullOrWhiteSpace(name) ? DownloadJobDisplay.Fallback : name.Trim();
        var body = state switch
        {
            DownloadJobState.Done => "Finished",
            DownloadJobState.Failed => "Failed",
            DownloadJobState.Cancelled => "Cancelled",
            _ => state.ToString()
        };
        return (title, body);
    }

    /// <summary>Batch notification: one summary for the whole batch (DRH-226 Q4).</summary>
    public static (string Title, string Body) BatchNotification(int finished, int failed, int cancelled = 0) =>
        ("Downloads complete", BatchSummary(finished, failed, cancelled));
}
