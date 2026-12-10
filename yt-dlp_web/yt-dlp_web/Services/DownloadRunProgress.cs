namespace yt_dlp_web.Services;

/// <summary>
/// Overall progress for one run of downloads (DRH-256): every job submitted since the
/// last moment nothing was active. <see cref="Finished"/> counts terminal jobs
/// (Done/Failed/Cancelled, the same "finished" the Downloads list summary uses) and
/// <see cref="Percent"/> is the average across the whole run — finished jobs count
/// 100, queued jobs 0, downloading jobs their clamped reported percent — so a batch
/// percent keeps rising across jobs instead of resetting per download.
/// </summary>
public sealed record DownloadRunProgressInfo(int Total, int Finished, double Percent)
{
    /// <summary>Run progress treating every job in the list as the run (fresh-list fallback).</summary>
    public static DownloadRunProgressInfo ForJobs(IReadOnlyList<DownloadJobSnapshot> jobs)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        if (jobs.Count == 0)
            return new DownloadRunProgressInfo(0, 0, 0);

        var finished = 0;
        var sum = 0d;
        foreach (var job in jobs)
        {
            switch (job.State)
            {
                case DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled:
                    finished++;
                    sum += 100;
                    break;
                case DownloadJobState.Downloading:
                    sum += Math.Clamp(job.Progress?.Percent ?? 0, 0, 100);
                    break;
                default: // Queued contributes 0.
                    break;
            }
        }

        return new DownloadRunProgressInfo(jobs.Count, finished, sum / jobs.Count);
    }
}

/// <summary>
/// Stateful run tracker fed with every snapshot Home renders (the tab title and the
/// sticky bar read <see cref="Current"/>). A run starts at the first snapshot with an
/// active job after an idle one and ends at the first idle snapshot after that; stale
/// terminal rows from earlier runs still in the list are excluded by seeding the run
/// with jobs created at or after the earliest active job. Jobs keep counting after
/// they leave the list (cleared/pruned mid-run), mirroring
/// <see cref="DownloadNotificationTracker"/>. Known small window, same as the tracker:
/// a job submitted and finished (possibly from another tab) between two observations
/// while this tab was idle never starts a run here.
/// </summary>
public sealed class DownloadRunProgressTracker
{
    private readonly HashSet<string> runIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> finishedIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> lastPercent = new(StringComparer.Ordinal);
    private bool runActive;
    private DateTimeOffset runSeedCreatedAt;

    /// <summary>Current run progress, or null while nothing is active.</summary>
    public DownloadRunProgressInfo? Current { get; private set; }

    public DownloadRunProgressInfo? Observe(IReadOnlyList<DownloadJobSnapshot> snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var active = snapshot
            .Where(job => job.State is DownloadJobState.Queued or DownloadJobState.Downloading)
            .ToList();

        if (active.Count == 0)
        {
            // Idle: the run is over. The tab-title end mark is handled separately.
            runActive = false;
            runIds.Clear();
            finishedIds.Clear();
            lastPercent.Clear();
            Current = null;
            return Current;
        }

        if (!runActive)
        {
            runActive = true;
            runIds.Clear();
            finishedIds.Clear();
            lastPercent.Clear();
            runSeedCreatedAt = active.Min(job => job.CreatedAt);
        }

        foreach (var job in snapshot)
        {
            var inRun = runIds.Contains(job.Id);
            if (!inRun && job.CreatedAt < runSeedCreatedAt)
                continue; // Residue from an earlier run, not this one.

            switch (job.State)
            {
                case DownloadJobState.Queued:
                    runIds.Add(job.Id);
                    lastPercent.Remove(job.Id);
                    break;
                case DownloadJobState.Downloading:
                    runIds.Add(job.Id);
                    lastPercent[job.Id] = Math.Clamp(job.Progress?.Percent ?? 0, 0, 100);
                    break;
                default: // Terminal: reached during this run (or seeded with it).
                    runIds.Add(job.Id);
                    finishedIds.Add(job.Id);
                    break;
            }
        }

        var finished = finishedIds.Count;
        var sum = 0d;
        foreach (var id in runIds)
            sum += finishedIds.Contains(id) ? 100 : lastPercent.GetValueOrDefault(id);

        Current = runIds.Count == 0
            ? null
            : new DownloadRunProgressInfo(runIds.Count, finished, sum / runIds.Count);
        return Current;
    }

    /// <summary>Swaps a retried job id for its replacement without double-counting the slot.</summary>
    public void ReplaceJob(string oldId, string newId)
    {
        ArgumentNullException.ThrowIfNull(oldId);
        ArgumentNullException.ThrowIfNull(newId);
        if (!runIds.Remove(oldId))
            return;
        runIds.Add(newId);
        finishedIds.Remove(oldId);
        lastPercent.Remove(oldId);
    }
}
