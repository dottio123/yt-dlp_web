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
    private static readonly TimeSpan IdleLimit = TimeSpan.FromHours(24);
    private readonly object _gate = new();
    private readonly Dictionary<string, Partition> _partitions = new(StringComparer.Ordinal);
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;

    public DownloadJobAdmission Submit(DownloadJobOwner owner, IReadOnlyList<DownloadJobSubmission> submissions, string? clientIp = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(submissions);
        if (submissions.Count is < 1 or > MaxBatch)
            return new(false, "Submit between 1 and 25 downloads at a time.", Array.Empty<DownloadJobSnapshot>());

        lock (_gate)
        {
            var partition = GetOrCreate(owner);
            if (partition.Jobs.Count + submissions.Count > MaxRows)
                return new(false, "Queue is full. Clear finished downloads before adding more.", Array.Empty<DownloadJobSnapshot>());
            var now = _clock.GetUtcNow();
            partition.LastActivity = now;
            var rows = submissions.Select(item => NewJob(item, owner.IsTabScoped, now, clientIp)).ToArray();
            foreach (var job in rows) partition.Jobs.Add(job.Id, job);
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

    public void RecordPageOpened(DownloadJobOwner owner)
    {
        lock (_gate) GetOrCreate(owner).LastActivity = _clock.GetUtcNow();
    }

    public bool UpdateProgress(DownloadJobOwner owner, string id, DownloadProgressUpdate update)
    {
        lock (_gate)
        {
            if (!TryFind(owner, id, out var partition, out var job) || IsTerminal(job.State)) return false;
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
            job.State = result.Success ? DownloadJobState.Done : explicitlyCancelled
                ? DownloadJobState.Cancelled : DownloadJobState.Failed;
            job.Diagnostic = Limit(result.FriendlyError ?? result.ErrorMessage ?? result.ErrorDetails);
            job.UpdatedAt = partition.LastActivity = _clock.GetUtcNow();
            job.Cancel = null;
            return true;
        }
    }

    public bool TryCancel(DownloadJobOwner owner, string id)
    {
        Action? cancel;
        lock (_gate)
        {
            if (!TryFind(owner, id, out var partition, out var job) || IsTerminal(job.State) || job.CancelClaimed)
                return false;
            job.CancelClaimed = true;
            cancel = job.Cancel;
            job.UpdatedAt = partition.LastActivity = _clock.GetUtcNow();
        }
        cancel?.Invoke();
        return true;
    }

    public bool ClearFinished(DownloadJobOwner owner)
    {
        lock (_gate)
        {
            if (!_partitions.TryGetValue(owner.Id, out var partition)) return false;
            var removed = partition.Jobs.Values.Where(job => IsTerminal(job.State)).Select(job => job.Id).ToArray();
            foreach (var id in removed) partition.Jobs.Remove(id);
            if (removed.Length > 0) partition.LastActivity = _clock.GetUtcNow();
            return removed.Length > 0;
        }
    }

    public bool TryRetry(DownloadJobOwner owner, string id, out DownloadJobSnapshot? replacement)
    {
        lock (_gate)
        {
            replacement = null;
            if (!TryFind(owner, id, out var partition, out var old) ||
                old.State is not (DownloadJobState.Failed or DownloadJobState.Cancelled) || old.RetryClaimed)
                return false;
            old.RetryClaimed = true;
            var now = partition.LastActivity = _clock.GetUtcNow();
            var retry = NewJob(new(old.Request, old.UseSavedCookies, old.KeepRunning), owner.IsTabScoped, now);
            partition.Jobs.Remove(id);
            partition.Jobs.Add(retry.Id, retry);
            replacement = Snapshot(retry);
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

    internal bool SetCancelCallback(DownloadJobOwner owner, string id, Action cancel)
    {
        lock (_gate)
        {
            if (!TryFind(owner, id, out _, out var job) || IsTerminal(job.State)) return false;
            job.Cancel = cancel;
            return true;
        }
    }

    internal bool TryGetExecution(DownloadJobOwner owner, string id, out DownloadJobExecution? execution)
    {
        lock (_gate)
        {
            if (!TryFind(owner, id, out _, out var job)) { execution = null; return false; }
            execution = new(id, Clone(job.Request), job.UseSavedCookies, job.KeepRunning, owner.IsTabScoped);
            return true;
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

    private Job NewJob(DownloadJobSubmission submission, bool tabScoped, DateTimeOffset now, string? clientIp = null)
    {
        var request = Clone(submission.Request);
        request.ClientIp = clientIp;
        return new Job
        {
            Id = Guid.NewGuid().ToString("N"), Request = request,
            UseSavedCookies = !tabScoped && submission.UseSavedCookies, KeepRunning = !tabScoped && submission.KeepRunning,
            State = DownloadJobState.Queued, CreatedAt = now, UpdatedAt = now
        };
    }

    private static DownloadJobSnapshot Snapshot(Job job) => new(job.Id, job.Request.Url ?? "", job.State,
        job.Progress is null ? null : Clone(job.Progress), job.Result is null ? null : Clone(job.Result),
        job.Diagnostic, job.CreatedAt, job.UpdatedAt);

    private static bool IsTerminal(DownloadJobState state) => state is DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled;
    private static string? Limit(string? value) => value is { Length: > 500 } ? value[..500] : value;
    private static DownloadProgressUpdate Clone(DownloadProgressUpdate value) => new()
    {
        Percent = value.Percent, Speed = Limit(value.Speed), Eta = Limit(value.Eta), DownloadedSize = Limit(value.DownloadedSize),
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
        Success = value.Success, ErrorMessage = Limit(value.ErrorMessage), ErrorDetails = Limit(value.ErrorDetails), ErrorCategory = value.ErrorCategory,
        FriendlyError = Limit(value.FriendlyError), ErrorHint = Limit(value.ErrorHint), Warning = Limit(value.Warning), IsSignInError = value.IsSignInError,
        SavedCookiesRejected = value.SavedCookiesRejected, Url = value.Url, File = value.File, ThumbnailUrl = value.ThumbnailUrl,
        ThumbnailFile = value.ThumbnailFile, Subtitles = value.Subtitles.Select(item => new DownloadFileResult { File = item.File, Url = item.Url }).ToList()
    };

    private sealed class Partition(DateTimeOffset now)
    {
        public DateTimeOffset LastActivity = now;
        public Dictionary<string, Job> Jobs { get; } = new(StringComparer.Ordinal);
    }
    private sealed class Job
    {
        public string Id = ""; public DownloadRequest Request = new(); public bool UseSavedCookies; public bool KeepRunning;
        public DownloadJobState State; public DownloadProgressUpdate? Progress; public DownloadResult? Result; public string? Diagnostic;
        public DateTimeOffset CreatedAt; public DateTimeOffset UpdatedAt; public bool RetryClaimed; public bool CancelClaimed; public Action? Cancel;
    }
}

internal sealed record DownloadJobExecution(string Id, DownloadRequest Request, bool UseSavedCookies, bool KeepRunning, bool IsTabScoped);
