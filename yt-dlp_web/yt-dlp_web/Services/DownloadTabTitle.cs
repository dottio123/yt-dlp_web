namespace yt_dlp_web.Services;

/// <summary>
/// Builds the tab title while downloads run (DRH-226: <c>42% · YT-DLP Web</c> for a
/// single download; DRH-256: <c>1 of 3 · 50% · YT-DLP Web</c> for a batch run —
/// finished/total over the current run with the run percent, finished counting 100 so
/// the percent keeps rising across the batch instead of resetting per download;
/// <c>✓ Done · YT-DLP Web</c> / <c>✕ Failed · YT-DLP Web</c> end marks); the idle title
/// is the normal page title. Notification copy lives in
/// <see cref="DownloadNotificationTracker"/>.
/// </summary>
public static class DownloadTabTitle
{
    public const string Brand = "YT-DLP Web";

    /// <summary>
    /// Tab title for a snapshot. While any job is queued or downloading, a run of more
    /// than one job (<paramref name="runProgress"/>, fed by
    /// <see cref="DownloadRunProgressTracker"/>; when omitted the snapshot's jobs are
    /// treated as the run) shows <c>N of M · P% · YT-DLP Web</c>. A single download keeps
    /// its own percent, omitted until it reports above zero. With nothing active, a
    /// non-null <paramref name="lastRunFailed"/> yields the end-state title until the tab
    /// is visible/focused again (the caller clears it then).
    /// </summary>
    public static string Title(IReadOnlyList<DownloadJobSnapshot> jobs, bool? lastRunFailed = null,
        DownloadRunProgressInfo? runProgress = null)
    {
        ArgumentNullException.ThrowIfNull(jobs);

        var active = jobs
            .Where(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading)
            .ToList();
        if (active.Count > 0)
        {
            var run = runProgress ?? DownloadRunProgressInfo.ForJobs(jobs);
            if (run.Total > 1)
            {
                var percent = (int)Math.Round(Math.Clamp(run.Percent, 0, 100), MidpointRounding.AwayFromZero);
                return $"{run.Finished} of {run.Total} · {percent}% · {Brand}";
            }

            if (active.Count == 1)
            {
                var job = active[0];
                return job.State == DownloadJobState.Downloading && job.Progress is { Percent: > 0 } progress
                    ? $"{(int)Math.Round(Math.Clamp(progress.Percent, 0, 100), MidpointRounding.AwayFromZero)}% · {Brand}"
                    : $"Downloading · {Brand}";
            }

            // Run info says one job but several are active (should not happen via the
            // tracker): fall back to counting the active jobs in this snapshot.
            return $"{active.Count} downloading · {Brand}";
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
