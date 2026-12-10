namespace yt_dlp_web.Services;

public enum DownloadJobState { Queued, Downloading, Done, Failed, Cancelled }

public sealed record DownloadJobOwner(string Id, bool IsTabScoped)
{
    public static DownloadJobOwner ForBrowser(string browserId) =>
        new(!string.IsNullOrWhiteSpace(browserId) ? browserId : throw new ArgumentException("Browser ID is required.", nameof(browserId)), false);

    public static DownloadJobOwner NewTab() => new("tab:" + Guid.NewGuid().ToString("N"), true);
}

public sealed record DownloadJobSubmission(DownloadRequest Request, bool UseSavedCookies = false, bool KeepRunning = false);

public sealed record DownloadJobSnapshot(
    string Id,
    string Url,
    string? Title,
    DownloadJobState State,
    DownloadProgressUpdate? Progress,
    DownloadResult? Result,
    string? Diagnostic,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record DownloadJobAdmission(bool Accepted, string? Error, IReadOnlyList<DownloadJobSnapshot> Jobs);

public sealed class DownloadJobRegistry(TimeProvider? timeProvider = null)
{
    private const int MaxBatch = 25;
    private const int MaxRows = 50;
    // Pruned/cleared terminal outcomes stay consumable by other tabs' trackers
    // (an ack from one tab must not drop a batch another tab has not counted
    // yet); bounded in count and time so the record cannot grow without limit.
    private const int MaxPrunedTerminal = 200;
    private static readonly TimeSpan PrunedTerminalLifetime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan IdleLimit = TimeSpan.FromHours(24);
    private readonly object _gate = new();
    private readonly Dictionary<string, Partition> _partitions = new(StringComparer.Ordinal);
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;

    public DownloadJobAdmission Submit(DownloadJobOwner owner, IReadOnlyList<DownloadJobSubmission> submissions, string? clientIp = null)
        => Submit(owner, submissions, clientIp, out _, createAttempts: false);

    internal DownloadJobAdmission Submit(DownloadJobOwner owner, IReadOnlyList<DownloadJobSubmission> submissions,
        string? clientIp, out DownloadJobAttempt[] attempts, bool createAttempts = true)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(submissions);
        attempts = [];
        if (submissions.Count is < 1 or > MaxBatch)
            return new(false, "Submit between 1 and 25 downloads at a time.", Array.Empty<DownloadJobSnapshot>());

        lock (_gate)
        {
            var partition = GetOrCreate(owner);
            if (!TryPruneOldestFinished(partition, partition.Jobs.Count + submissions.Count - MaxRows))
            {
                // When nothing is queued or running the only blockers are finished
                // rows no tracker has acknowledged yet, so the cancel advice is wrong.
                var nothingActive = partition.Jobs.Values.All(job => IsTerminal(job.State));
                return new(false, nothingActive
                    ? "Finished downloads are still updating; try again."
                    : "Queue is full. Cancel a queued or running download before adding more.", Array.Empty<DownloadJobSnapshot>());
            }
            var now = _clock.GetUtcNow();
            partition.LastActivity = now;
            var rows = submissions.Select(item => NewJob(owner, item, now, clientIp, createAttempts)).ToArray();
            foreach (var job in rows) partition.Jobs.Add(job.Id, job);
            if (createAttempts)
                attempts = rows.Select(job => job.Attempt!).ToArray();
            return new(true, null, rows.Select(Snapshot).ToArray());
        }
    }

    public IReadOnlyList<DownloadJobSnapshot> List(DownloadJobOwner owner)
    {
        lock (_gate)
            return _partitions.TryGetValue(owner.Id, out var partition)
                ? partition.Jobs.Values.OrderBy(job => job.CreatedAt).Select(Snapshot).ToArray()
                : Array.Empty<DownloadJobSnapshot>();
    }

    // Terminal rows removed by pruning or ClearFinished, kept briefly so a tab
    // whose tracker had not counted them yet (frozen/disconnected, or simply a
    // slower render) can still consume their outcomes. Expired entries and
    // entries past MaxPrunedTerminal are dropped; see RecordPruned.
    public IReadOnlyList<DownloadJobSnapshot> ListPrunedTerminal(DownloadJobOwner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        lock (_gate)
        {
            if (!_partitions.TryGetValue(owner.Id, out var partition))
                return Array.Empty<DownloadJobSnapshot>();
            PurgeExpiredPruned(partition, _clock.GetUtcNow());
            return partition.PrunedTerminal.Values
                .OrderBy(entry => entry.PrunedAt)
                .Select(entry => CloneSnapshot(entry.Snapshot))
                .ToArray();
        }
    }

    // Home calls this after a render in which <DownloadNotifier> fed the current
    // snapshot to the notification tracker. A finished row is only prunable once
    // observed this way by some tab; the ack is per partition, so it cannot prove
    // another tab's tracker counted it — pruned/cleared rows therefore also leave
    // a short-lived record (ListPrunedTerminal) that trackers still consume.
    public void MarkTerminalObserved(DownloadJobOwner owner, IReadOnlyList<string> jobIds)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(jobIds);
        lock (_gate)
        {
            if (!_partitions.TryGetValue(owner.Id, out var partition)) return;
            foreach (var id in jobIds)
                if (partition.Jobs.TryGetValue(id, out var job) && IsTerminal(job.State))
                    job.ObservedTerminal = true;
        }
    }

    public void RecordPageOpened(DownloadJobOwner owner)
    {
        lock (_gate)
            if (_partitions.TryGetValue(owner.Id, out var partition))
                partition.LastActivity = _clock.GetUtcNow();
    }

    public bool UpdateProgress(DownloadJobOwner owner, string id, DownloadProgressUpdate update)
    {
        lock (_gate)
        {
            if (!TryFind(owner, id, out var partition, out var job) || IsTerminal(job.State)) return false;
            if (!string.IsNullOrWhiteSpace(update.Title)) job.Title = Limit(update.Title);
            job.Progress = Clone(update);
            if (update.IsAcquired) job.State = DownloadJobState.Downloading;
            job.UpdatedAt = _clock.GetUtcNow();
            return true;
        }
    }

    public bool Finish(DownloadJobOwner owner, string id, DownloadResult result, bool explicitlyCancelled = false)
    {
        ArgumentNullException.ThrowIfNull(result);
        lock (_gate)
        {
            if (!TryFind(owner, id, out var partition, out var job) || IsTerminal(job.State)) return false;
            job.Result = Clone(result);
            job.State = result.Success ? DownloadJobState.Done :
                !result.TimedOut && (explicitlyCancelled || job.Attempt?.CancellationFinished != null)
                    ? DownloadJobState.Cancelled : DownloadJobState.Failed;
            job.Diagnostic = Limit(result.FriendlyError ?? result.ErrorMessage ?? result.ErrorDetails);
            job.UpdatedAt = partition.LastActivity = _clock.GetUtcNow();
            job.Attempt = null;
            return true;
        }
    }

    public bool TryCancel(DownloadJobOwner owner, string id)
    {
        var attempt = ClaimCancellation(owner, id);
        if (attempt == null) return false;
        attempt.SignalCancellation();
        return true;
    }

    internal DownloadJobAttempt? ClaimCancellation(DownloadJobOwner owner, string id)
    {
        lock (_gate)
        {
            if (!TryFind(owner, id, out var partition, out var job) || job.Attempt is not { } active ||
                active.CancellationFinished != null)
                return null;
            active.CancellationFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
            job.UpdatedAt = partition.LastActivity = _clock.GetUtcNow();
            return active;
        }
    }

    internal bool CanStart(DownloadJobAttempt attempt)
    {
        lock (_gate)
            return TryFind(attempt.Owner, attempt.Id, out _, out var job) && job.Attempt == attempt &&
                attempt.CancellationFinished == null;
    }

    public bool ClearFinished(DownloadJobOwner owner)
    {
        lock (_gate)
        {
            if (!_partitions.TryGetValue(owner.Id, out var partition)) return false;
            var removed = partition.Jobs.Values.Where(job => IsTerminal(job.State)).ToArray();
            foreach (var job in removed)
            {
                RecordPruned(partition, job);
                partition.Jobs.Remove(job.Id);
            }
            if (removed.Length > 0) partition.LastActivity = _clock.GetUtcNow();
            return removed.Length > 0;
        }
    }

    // Drops the oldest finished rows (earliest CreatedAt, then earliest UpdatedAt) until
    // `excess` rows are gone. Queued/Downloading rows are never dropped, and neither are
    // finished rows no tracker has observed yet (MarkTerminalObserved), so a queue
    // full of active or just-finished work still rejects instead of growing past MaxRows.
    // Pruning is atomic: when droppable rows cannot make room, nothing is dropped and
    // the caller rejects. Dropped rows leave a pruned record (RecordPruned) because
    // the observing ack may have come from another tab than the pending tracker.
    private bool TryPruneOldestFinished(Partition partition, int excess)
    {
        PurgeExpiredPruned(partition, _clock.GetUtcNow());
        if (excess <= 0) return true;
        var droppable = partition.Jobs.Values
            .Where(job => IsTerminal(job.State) && job.ObservedTerminal)
            .OrderBy(job => job.CreatedAt)
            .ThenBy(job => job.UpdatedAt)
            .ToArray();
        if (droppable.Length < excess) return false;
        foreach (var job in droppable.Take(excess))
        {
            RecordPruned(partition, job);
            partition.Jobs.Remove(job.Id);
        }
        return true;
    }

    // Remembers a terminal row about to leave the partition so trackers that have
    // not counted it yet can still do so from ListPrunedTerminal. Lock held by caller.
    private void RecordPruned(Partition partition, Job job)
    {
        var now = _clock.GetUtcNow();
        PurgeExpiredPruned(partition, now);
        partition.PrunedTerminal[job.Id] = new PrunedTerminal(Snapshot(job), now);
        while (partition.PrunedTerminal.Count > MaxPrunedTerminal)
        {
            var oldest = partition.PrunedTerminal
                .OrderBy(entry => entry.Value.PrunedAt)
                .First().Key;
            partition.PrunedTerminal.Remove(oldest);
        }
    }

    private static void PurgeExpiredPruned(Partition partition, DateTimeOffset now)
    {
        if (partition.PrunedTerminal.Count == 0) return;
        var cutoff = now - PrunedTerminalLifetime;
        foreach (var id in partition.PrunedTerminal
            .Where(entry => entry.Value.PrunedAt <= cutoff)
            .Select(entry => entry.Key)
            .ToArray())
            partition.PrunedTerminal.Remove(id);
    }

    public bool TryRetry(DownloadJobOwner owner, string id, out DownloadJobSnapshot? replacement)
        => TryRetry(owner, id, out replacement, out _, createAttempt: false);

    internal bool TryRetry(DownloadJobOwner owner, string id, out DownloadJobSnapshot? replacement,
        out DownloadJobAttempt? attempt, bool createAttempt = true, bool? useSavedCookies = null)
    {
        lock (_gate)
        {
            replacement = null;
            attempt = null;
            if (!TryFind(owner, id, out var partition, out var old) ||
                old.State is not (DownloadJobState.Failed or DownloadJobState.Cancelled))
                return false;
            var now = partition.LastActivity = _clock.GetUtcNow();
            var retry = NewJob(owner, new(old.Request, useSavedCookies ?? old.UseSavedCookies, old.KeepRunning),
                now, old.Request.ClientIp, createAttempt);
            retry.Title = old.Title;
            partition.Jobs.Remove(id);
            partition.Jobs.Add(retry.Id, retry);
            replacement = Snapshot(retry);
            attempt = retry.Attempt;
            return true;
        }
    }

    public int SweepIdle()
    {
        lock (_gate)
        {
            var cutoff = _clock.GetUtcNow() - IdleLimit;
            var expired = _partitions.Where(pair => pair.Value.LastActivity <= cutoff &&
                pair.Value.Jobs.Values.All(job => IsTerminal(job.State))).Select(pair => pair.Key).ToArray();
            foreach (var key in expired) _partitions.Remove(key);
            return expired.Length;
        }
    }

    private Partition GetOrCreate(DownloadJobOwner owner)
    {
        if (string.IsNullOrWhiteSpace(owner.Id)) throw new ArgumentException("Owner ID is required.", nameof(owner));
        if (!_partitions.TryGetValue(owner.Id, out var partition))
            _partitions.Add(owner.Id, partition = new Partition(_clock.GetUtcNow()));
        return partition;
    }

    private bool TryFind(DownloadJobOwner owner, string id, out Partition partition, out Job job)
    {
        if (_partitions.TryGetValue(owner.Id, out partition!) && partition.Jobs.TryGetValue(id, out job!)) return true;
        partition = null!; job = null!; return false;
    }

    private static Job NewJob(DownloadJobOwner owner, DownloadJobSubmission submission, DateTimeOffset now,
        string? clientIp, bool createAttempt)
    {
        var request = Clone(submission.Request);
        request.ClientIp = clientIp;
        var job = new Job
        {
            Id = Guid.NewGuid().ToString("N"), Request = request,
            UseSavedCookies = !owner.IsTabScoped && submission.UseSavedCookies,
            KeepRunning = !owner.IsTabScoped && submission.KeepRunning,
            State = DownloadJobState.Queued, CreatedAt = now, UpdatedAt = now
        };
        if (createAttempt)
            job.Attempt = new(owner, job.Id, Clone(request), job.UseSavedCookies, job.KeepRunning);
        return job;
    }

    private static DownloadJobSnapshot Snapshot(Job job) => new(job.Id, job.Request.Url ?? "", job.Title, job.State,
        job.Progress is null ? null : Clone(job.Progress), job.Result is null ? null : Clone(job.Result),
        job.Diagnostic, job.CreatedAt, job.UpdatedAt);

    private static DownloadJobSnapshot CloneSnapshot(DownloadJobSnapshot snapshot) => snapshot with
    {
        Progress = snapshot.Progress is null ? null : Clone(snapshot.Progress),
        Result = snapshot.Result is null ? null : Clone(snapshot.Result)
    };

    private static bool IsTerminal(DownloadJobState state) => state is DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled;
    private static string? Limit(string? value) => value is { Length: > 500 } ? value[..500] : value;
    private static DownloadProgressUpdate Clone(DownloadProgressUpdate value) => new()
    {
        Percent = value.Percent, Title = Limit(value.Title), Speed = Limit(value.Speed), Eta = Limit(value.Eta), DownloadedSize = Limit(value.DownloadedSize),
        TotalSize = Limit(value.TotalSize), StatusMessage = Limit(value.StatusMessage) ?? "", IsIndeterminate = value.IsIndeterminate, IsAcquired = value.IsAcquired
    };
    private static DownloadRequest Clone(DownloadRequest value) => new()
    {
        Url = value.Url, Format = value.Format, Quality = value.Quality, PreferMp4 = value.PreferMp4, ClientIp = value.ClientIp,
        ExtractAudio = value.ExtractAudio, AudioFormat = value.AudioFormat, DownloadSubs = value.DownloadSubs, SubLangs = value.SubLangs,
        IncludeThumbnail = value.IncludeThumbnail, EmbedMetadata = value.EmbedMetadata, EmbedChapters = value.EmbedChapters,
        EmbedThumbnail = value.EmbedThumbnail, EmbedSubs = value.EmbedSubs, ClipStart = value.ClipStart, ClipEnd = value.ClipEnd,
        SponsorBlockMode = value.SponsorBlockMode, SponsorBlockCategories = value.SponsorBlockCategories.ToList()
    };
    private static DownloadResult Clone(DownloadResult value) => new()
    {
        Success = value.Success, TimedOut = value.TimedOut, ErrorMessage = Limit(value.ErrorMessage), ErrorDetails = Limit(value.ErrorDetails), ErrorCategory = value.ErrorCategory,
        FriendlyError = Limit(value.FriendlyError), ErrorHint = Limit(value.ErrorHint), Warning = Limit(value.Warning), IsSignInError = value.IsSignInError,
        SavedCookiesRejected = value.SavedCookiesRejected, Url = value.Url, File = value.File, ThumbnailUrl = value.ThumbnailUrl,
        ThumbnailFile = value.ThumbnailFile, Subtitles = value.Subtitles.Select(item => new DownloadFileResult { File = item.File, Url = item.Url }).ToList()
    };

    private sealed class Partition(DateTimeOffset now)
    {
        public DateTimeOffset LastActivity = now;
        public Dictionary<string, Job> Jobs { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, PrunedTerminal> PrunedTerminal { get; } = new(StringComparer.Ordinal);
    }
    private sealed record PrunedTerminal(DownloadJobSnapshot Snapshot, DateTimeOffset PrunedAt);
    private sealed class Job
    {
        public string Id = ""; public DownloadRequest Request = new(); public string? Title; public bool UseSavedCookies; public bool KeepRunning;
        public DownloadJobState State; public bool ObservedTerminal; public DownloadProgressUpdate? Progress; public DownloadResult? Result; public string? Diagnostic;
        public DateTimeOffset CreatedAt; public DateTimeOffset UpdatedAt; public DownloadJobAttempt? Attempt;
    }
}
