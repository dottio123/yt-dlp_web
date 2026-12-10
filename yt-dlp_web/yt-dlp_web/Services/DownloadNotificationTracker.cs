namespace yt_dlp_web.Services;

/// <summary>Which moment a <see cref="DownloadNotification"/> announces.</summary>
public enum DownloadNotificationKind
{
    /// <summary>A job (or a whole batch) finished or failed; background-tab only (DRH-226 Q2).</summary>
    Ended,

    /// <summary>A submit just started; shown even while the tab is visible (Q15 addendum).</summary>
    Started
}

/// <summary>
/// A notification the UI should show (name/outcome only — never a URL or path).
/// Batch summaries carry the submit's <see cref="BatchId"/> so each batch gets its own
/// browser notification tag and cannot replace another batch's summary.
/// </summary>
public sealed record DownloadNotification(
    string Title, string Body, string? JobId, string? BatchId = null,
    DownloadNotificationKind Kind = DownloadNotificationKind.Ended);

/// <summary>
/// Result of one <see cref="DownloadNotificationTracker.Observe"/> pass. Started
/// notifications travel separately from the (unchanged) finish/fail list so existing
/// end-of-job handling — and its background-only rule — is untouched; the caller
/// shows started ones even in a visible tab.
/// </summary>
public sealed record DownloadTrackerObservation(
    IReadOnlyList<DownloadNotification> Notifications, bool? LastRunFailed,
    IReadOnlyList<DownloadNotification> StartedNotifications);

/// <summary>
/// Pure end-of-job state machine for browser notifications and the tab-title end mark
/// (DRH-226 Q1/Q2/Q4/Q7). Home registers the job ids of each submit (one id = a single
/// download, several = one batch with its own summary), then feeds every snapshot to
/// <see cref="Observe"/>. Outcomes are counted at the terminal transition, so clearing a
/// finished job mid-batch does not drop it, repeated snapshots never re-notify, and
/// overlapping batches stay separate. Each Register also queues one started announcement
/// (flushed on the next Observe, foreground or background; retries via
/// <see cref="ReplaceJob"/> do not re-announce a start). The end mark is frozen only when a
/// run ends while the tab is in the background; the caller clears it when the tab is activated again.
/// A job pruned/cleared by another tab before this tracker observed it can still be
/// counted from the registry's short-lived pruned record, supplied as
/// <paramref name="prunedTerminal"/>: pending ids found there count as finished
/// exactly like a live terminal row. Known small window: that record lives only
/// 2 minutes in the registry, so a tracker that next observes after it expires
/// (e.g. a tab frozen longer than that) still loses the outcome.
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

    // One queued "started" announcement per Register call, flushed (and title-resolved
    // against that pass's snapshot) on the next Observe. Kept apart from singles/batches
    // so pruning a not-yet-seen job cannot silently drop its started announcement.
    private sealed record PendingStarted(string? JobId, string? BatchId, int Count);

    private readonly List<PendingStarted> pendingStarted = [];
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
            pendingStarted.Add(new PendingStarted(jobIds[0], null, 1));
            return;
        }

        var batch = new Batch(Guid.NewGuid().ToString("N"));
        pendingStarted.Add(new PendingStarted(null, batch.Id, jobIds.Count));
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
        // A retry before the first Observe keeps its (still unannounced) started slot,
        // now looking up the replacement's name; an already-announced start is not repeated.
        for (var i = 0; i < pendingStarted.Count; i++)
            if (pendingStarted[i].JobId == oldId)
                pendingStarted[i] = pendingStarted[i] with { JobId = newId };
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

    public DownloadTrackerObservation Observe(IReadOnlyList<DownloadJobSnapshot> snapshot, bool isBackground,
        IReadOnlyList<DownloadJobSnapshot>? prunedTerminal = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        // Pruned/cleared terminal rows ride along for counting only; a live row
        // with the same id (snapshot taken before the prune) wins this pass and
        // the pruned copy counts on the next one if still tracked.
        var effective = snapshot;
        if (prunedTerminal is { Count: > 0 })
        {
            var liveIds = snapshot.Select(job => job.Id).ToHashSet(StringComparer.Ordinal);
            effective = snapshot
                .Concat(prunedTerminal.Where(job => !liveIds.Contains(job.Id)))
                .ToArray();
        }

        // Started announcements flush first, in Register order and regardless of
        // background (the Q2 exception for starts only): a job can rarely already be
        // terminal on its first snapshot, and its start still precedes that outcome.
        // Flushing before the pruning below means a job cleared before its first
        // Observe is announced by id alone (generic name) instead of being lost.
        var startedNotifications = new List<DownloadNotification>(pendingStarted.Count);
        foreach (var pending in pendingStarted)
        {
            if (pending.JobId is { } jobId)
            {
                var job = effective.FirstOrDefault(candidate => candidate.Id == jobId);
                startedNotifications.Add(new DownloadNotification(
                    job is null ? DownloadJobDisplay.Fallback : NotificationName(job),
                    "Download started", jobId, null, DownloadNotificationKind.Started));
            }
            else
            {
                startedNotifications.Add(new DownloadNotification(
                    "Downloads started", $"{pending.Count} downloads started",
                    null, pending.BatchId, DownloadNotificationKind.Started));
            }
        }
        pendingStarted.Clear();

        var snapshotIds = effective.Select(job => job.Id).ToHashSet(StringComparer.Ordinal);
        terminalSeen.IntersectWith(snapshotIds);
        singles.IntersectWith(snapshotIds);
        foreach (var batch in batches.Values)
            batch.Pending.IntersectWith(snapshotIds);

        var tracked = new HashSet<string>(singles, StringComparer.Ordinal);
        foreach (var batch in batches.Values)
            tracked.UnionWith(batch.Pending);
        tracked.UnionWith(jobBatch.Keys);

        var hasActive = effective.Any(job => tracked.Contains(job.Id) &&
            job.State is DownloadJobState.Queued or DownloadJobState.Downloading);
        if (hasActive && !runActive)
        {
            runFailed = null;
            LastRunFailed = null;
        }

        var notifications = new List<DownloadNotification>();
        foreach (var job in effective)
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

        return new DownloadTrackerObservation(notifications, LastRunFailed, startedNotifications);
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
