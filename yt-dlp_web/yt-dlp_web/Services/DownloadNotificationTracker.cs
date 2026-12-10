namespace yt_dlp_web.Services;

/// <summary>
/// A notification the UI should show (name/outcome only — never a URL or path).
/// Batch summaries carry the submit's <see cref="BatchId"/> so each batch gets its own
/// browser notification tag and cannot replace another batch's summary.
/// </summary>
public sealed record DownloadNotification(string Title, string Body, string? JobId, string? BatchId = null);

/// <summary>Result of one <see cref="DownloadNotificationTracker.Observe"/> pass.</summary>
public sealed record DownloadTrackerObservation(IReadOnlyList<DownloadNotification> Notifications, bool? LastRunFailed);

/// <summary>
/// Pure end-of-job state machine for browser notifications and the tab-title end mark
/// (DRH-226 Q1/Q2/Q4/Q7). Home registers the job ids of each submit (one id = a single
/// download, several = one batch with its own summary), then feeds every snapshot to
/// <see cref="Observe"/>. Outcomes are counted at the terminal transition, so clearing a
/// finished job mid-batch does not drop it, repeated snapshots never re-notify, and
/// overlapping batches stay separate. The end mark is frozen only when a run ends while
/// the tab is in the background; the caller clears it when the tab is activated again.
/// Known small window: a job that ends and is cleared (possibly from another tab with
/// the same owner) inside one refresh interval is never observed terminal, so it is
/// pruned from its batch uncounted (batch summary under-counts; a single is not notified).
/// </summary>
public sealed class DownloadNotificationTracker
{
    private sealed class Batch
    {
        public Batch(string id)
        {
            Id = id;
        }

        public string Id { get; }
        public HashSet<string> Pending { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, DownloadJobState> Counted { get; } = new(StringComparer.Ordinal);
        public int Finished;
        public int Failed;
        public int Cancelled;
    }

    private readonly HashSet<string> singles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Batch> batches = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> jobBatch = new(StringComparer.Ordinal);
    private readonly HashSet<string> terminalSeen = new(StringComparer.Ordinal);
    private bool? runFailed;
    private bool runActive;

    /// <summary>Frozen end-of-run mark for the tab title (null = normal title).</summary>
    public bool? LastRunFailed { get; private set; }

    public void ClearEndMark() => LastRunFailed = null;

    /// <summary>Registers one submit: a single job, or a batch when several ids arrive together.</summary>
    public void Register(IReadOnlyList<string> jobIds)
    {
        ArgumentNullException.ThrowIfNull(jobIds);
        if (jobIds.Count == 0)
            return;
        if (jobIds.Count == 1)
        {
            singles.Add(jobIds[0]);
            return;
        }

        var batch = new Batch(Guid.NewGuid().ToString("N"));
        foreach (var id in jobIds)
        {
            batch.Pending.Add(id);
            jobBatch[id] = batch.Id;
        }
        batches.Add(batch.Id, batch);
    }

    /// <summary>
    /// Swaps a retried job id for its replacement. A counted terminal outcome is un-counted
    /// so the replacement's outcome replaces it instead of double-counting the slot.
    /// </summary>
    public void ReplaceJob(string oldId, string newId)
    {
        terminalSeen.Remove(oldId);
        if (singles.Remove(oldId))
        {
            singles.Add(newId);
            return;
        }

        if (jobBatch.TryGetValue(oldId, out var batchId) && batches.TryGetValue(batchId, out var batch))
        {
            if (batch.Counted.TryGetValue(oldId, out var state))
            {
                switch (state)
                {
                    case DownloadJobState.Done:
                        batch.Finished--;
                        break;
                    case DownloadJobState.Failed:
                        batch.Failed--;
                        break;
                    case DownloadJobState.Cancelled:
                        batch.Cancelled--;
                        break;
                }
                batch.Counted.Remove(oldId);
            }
            batch.Pending.Remove(oldId);
            batch.Pending.Add(newId);
            jobBatch.Remove(oldId);
            jobBatch[newId] = batchId;
            return;
        }

        // Already notified/completed (or never tracked): the replacement is a fresh single.
        singles.Add(newId);
    }

    public DownloadTrackerObservation Observe(IReadOnlyList<DownloadJobSnapshot> snapshot, bool isBackground)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var snapshotIds = snapshot.Select(job => job.Id).ToHashSet(StringComparer.Ordinal);
        terminalSeen.IntersectWith(snapshotIds);
        singles.IntersectWith(snapshotIds);
        foreach (var batch in batches.Values)
            batch.Pending.IntersectWith(snapshotIds);

        var tracked = new HashSet<string>(singles, StringComparer.Ordinal);
        foreach (var batch in batches.Values)
            tracked.UnionWith(batch.Pending);
        tracked.UnionWith(jobBatch.Keys);

        var hasActive = snapshot.Any(job => tracked.Contains(job.Id) &&
            job.State is DownloadJobState.Queued or DownloadJobState.Downloading);
        if (hasActive && !runActive)
        {
            runFailed = null;
            LastRunFailed = null;
        }

        var notifications = new List<DownloadNotification>();
        foreach (var job in snapshot)
        {
            if (job.State is not (DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled))
                continue;
            if (!tracked.Contains(job.Id) || !terminalSeen.Add(job.Id))
                continue;

            if (job.State == DownloadJobState.Failed)
                runFailed = true;
            else if (job.State == DownloadJobState.Done)
                runFailed ??= false;

            if (singles.Remove(job.Id))
            {
                if (job.State is DownloadJobState.Done or DownloadJobState.Failed)
                    notifications.Add(new DownloadNotification(
                        NotificationName(job), job.State == DownloadJobState.Done ? "Finished" : "Failed", job.Id));
                continue;
            }

            if (jobBatch.TryGetValue(job.Id, out var batchId) && batches.TryGetValue(batchId, out var batch) &&
                batch.Pending.Remove(job.Id))
            {
                batch.Counted[job.Id] = job.State;
                switch (job.State)
                {
                    case DownloadJobState.Done:
                        batch.Finished++;
                        break;
                    case DownloadJobState.Failed:
                        batch.Failed++;
                        break;
                    default:
                        batch.Cancelled++;
                        break;
                }
            }
        }

        foreach (var batch in batches.Values.ToArray())
        {
            if (batch.Pending.Count > 0)
                continue;
            batches.Remove(batch.Id);
            foreach (var id in batch.Counted.Keys)
                jobBatch.Remove(id);
            // All-cancelled batches were cancelled by the user: nothing to announce.
            if (batch.Finished + batch.Failed > 0)
                notifications.Add(new DownloadNotification("Downloads complete", BatchSummary(batch), null, batch.Id));
        }

        if (hasActive)
        {
            runActive = true;
        }
        else
        {
            runActive = false;
            if (runFailed is not null)
            {
                LastRunFailed = isBackground ? runFailed : null;
                runFailed = null;
            }
        }

        return new DownloadTrackerObservation(notifications, LastRunFailed);
    }

    private static string BatchSummary(Batch batch)
    {
        var parts = new List<string>();
        if (batch.Finished > 0) parts.Add($"{batch.Finished} finished");
        if (batch.Failed > 0) parts.Add($"{batch.Failed} failed");
        if (batch.Cancelled > 0) parts.Add($"{batch.Cancelled} cancelled");
        return string.Join(", ", parts);
    }

    // Title or file name only (DRH-226 lead decision): never the submitted URL, never a
    // full path. With neither known, fall back to the URL host or a generic name.
    private static string NotificationName(DownloadJobSnapshot job)
    {
        if (!string.IsNullOrWhiteSpace(job.Title))
            return job.Title.Trim();

        var file = job.Result?.File;
        if (!string.IsNullOrWhiteSpace(file))
            return Path.GetFileName(file);

        return Uri.TryCreate(job.Url, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host)
            ? uri.Host
            : DownloadJobDisplay.Fallback;
    }
}
