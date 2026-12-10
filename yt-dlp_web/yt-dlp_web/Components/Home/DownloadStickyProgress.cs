using System.Globalization;
using yt_dlp_web.Services;

namespace yt_dlp_web.Components.Home;

/// <summary>What the sticky mini progress bar shows for one snapshot (Q15 addendum).</summary>
/// <param name="Label">The single active job's title, or "N downloading" for several.</param>
/// <param name="PercentLabel">Overall percent text, or null while nothing reports progress.</param>
/// <param name="Percent">Bar fill 0-100 (average of reporting jobs, clamped).</param>
/// <param name="IsIndeterminate">True when no active job reports a percent yet.</param>
/// <param name="ActiveCount">Queued + downloading jobs.</param>
public sealed record DownloadStickyProgressInfo(
    string Label, string? PercentLabel, double Percent, bool IsIndeterminate, int ActiveCount);

/// <summary>
/// Pure text/visibility logic for the sticky mini progress bar: shown only while the
/// Downloads card is out of view and downloads are active. The percent mirrors the tab
/// title (average across downloading jobs reporting above zero; queued jobs count
/// toward the active count but not the average).
/// </summary>
public static class DownloadStickyProgress
{
    public static bool ShouldShow(IReadOnlyList<DownloadJobSnapshot> jobs, bool downloadsCardOutOfView)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        return downloadsCardOutOfView &&
            jobs.Any(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading);
    }

    public static DownloadStickyProgressInfo? Build(IReadOnlyList<DownloadJobSnapshot> jobs, bool downloadsCardOutOfView)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        if (!ShouldShow(jobs, downloadsCardOutOfView))
            return null;

        var active = jobs
            .Where(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading)
            .ToList();
        var reporting = active
            .Where(job => job.State == DownloadJobState.Downloading && job.Progress is { Percent: > 0 })
            .Select(job => Math.Clamp(job.Progress!.Percent, 0, 100))
            .ToList();
        var percent = reporting.Count == 0 ? (double?)null : reporting.Average();
        // Label percent rounds like the tab title; the bar fill keeps the raw average.
        var percentText = percent is { } value
            ? (int)Math.Round(value, MidpointRounding.AwayFromZero)
            : (int?)null;

        string label;
        string? percentLabel;
        if (active.Count == 1)
        {
            var job = active[0];
            label = DownloadJobDisplay.Title(job.State, job.Title, job.Url, job.Result?.File);
            percentLabel = percentText is { } rounded
                ? rounded.ToString(CultureInfo.InvariantCulture) + "%"
                : job.State == DownloadJobState.Queued ? "Queued" : null;
        }
        else
        {
            label = $"{active.Count} downloading";
            percentLabel = percentText is { } rounded
                ? rounded.ToString(CultureInfo.InvariantCulture) + "%"
                : null;
        }

        return new DownloadStickyProgressInfo(
            label,
            percentLabel,
            percent is { } fill ? Math.Clamp(fill, 0, 100) : 0,
            percent is null,
            active.Count);
    }
}
