using System.Globalization;
using yt_dlp_web.Services;

namespace yt_dlp_web.Components.Home;

/// <summary>What the sticky mini progress bar shows for one snapshot (Q15 addendum).</summary>
/// <param name="Label">The single active job's title, or "N of M downloading" for a batch run.</param>
/// <param name="PercentLabel">Run percent text, or null for a single job with nothing reported yet.</param>
/// <param name="Percent">Bar fill 0-100 (run average; for a single job its own clamped percent).</param>
/// <param name="IsIndeterminate">True when a single job reports no percent yet.</param>
/// <param name="ActiveCount">Queued + downloading jobs in the snapshot.</param>
public sealed record DownloadStickyProgressInfo(
    string Label, string? PercentLabel, double Percent, bool IsIndeterminate, int ActiveCount);

/// <summary>
/// Pure text/visibility logic for the sticky mini progress bar: shown only while the
/// Downloads card is not fully in view and downloads are active. "Not fully in view"
/// (DRH-256) replaced "fully out of view": observing the whole card meant a tall batch
/// card still intersected the viewport even at maximum scroll on short pages, so the
/// bar never appeared during batches (a single short card scrolled away easily). The
/// percent mirrors the tab title: run-based over the current run (DRH-256), finished
/// counting 100 and queued 0, via <paramref name="runProgress"/> when the caller fed a
/// <see cref="DownloadRunProgressTracker"/>.
/// </summary>
public static class DownloadStickyProgress
{
    public static bool ShouldShow(IReadOnlyList<DownloadJobSnapshot> jobs, bool downloadsCardNotFullyVisible)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        return downloadsCardNotFullyVisible &&
            jobs.Any(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading);
    }

    public static DownloadStickyProgressInfo? Build(IReadOnlyList<DownloadJobSnapshot> jobs, bool downloadsCardNotFullyVisible,
        DownloadRunProgressInfo? runProgress = null)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        if (!ShouldShow(jobs, downloadsCardNotFullyVisible))
            return null;

        var active = jobs
            .Where(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading)
            .ToList();
        var run = runProgress ?? DownloadRunProgressInfo.ForJobs(jobs);

        if (run.Total > 1)
        {
            var percent = Math.Clamp(run.Percent, 0, 100);
            var percentText = (int)Math.Round(percent, MidpointRounding.AwayFromZero);
            return new DownloadStickyProgressInfo(
                $"{run.Finished} of {run.Total} downloading",
                percentText.ToString(CultureInfo.InvariantCulture) + "%",
                percent,
                false,
                active.Count);
        }

        var job = active[0];
        double? percentValue = job.State == DownloadJobState.Downloading && job.Progress is { Percent: > 0 } progress
            ? Math.Clamp(progress.Percent, 0, 100)
            : null;
        var label = DownloadJobDisplay.Title(job.State, job.Title, job.Url, job.Result?.File);
        var percentLabel = percentValue is { } rounded
            ? ((int)Math.Round(rounded, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture) + "%"
            : job.State == DownloadJobState.Queued ? "Queued" : null;

        return new DownloadStickyProgressInfo(
            label,
            percentLabel,
            percentValue ?? 0,
            percentValue is null,
            active.Count);
    }
}
