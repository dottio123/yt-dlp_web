using yt_dlp_web.Services;

namespace yt_dlp_web.Components.Home;

/// <summary>
/// Bounded record of terminal outcomes for notification clicks (DRH-255).
/// Only jobs that can produce a clickable notification in this tab are kept
/// (caller passes <c>canProduceClick</c> for locally submitted singles), and
/// only compact details: Done/Cancelled keep just the state (the outcome is
/// all the click handling needs), Failed also keeps its final snapshot for
/// re-showing the error. Entries expire after <see cref="Lifetime"/> and the
/// oldest are evicted past <see cref="MaxEntries"/>, so an open circuit cannot
/// retain result payloads indefinitely.
/// </summary>
public sealed class TerminalClickHistory(TimeProvider? timeProvider = null)
{
    public const int MaxEntries = 100;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private sealed record Entry(DownloadJobState State, DownloadJobSnapshot? Failure, DateTimeOffset RecordedAt);

    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly Queue<string> order = new();
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public int Count
    {
        get
        {
            PurgeExpired(clock.GetUtcNow());
            return entries.Count;
        }
    }

    public void Remember(DownloadJobSnapshot job, bool canProduceClick)
    {
        ArgumentNullException.ThrowIfNull(job);
        // Cancelled singles never notify, and non-terminal rows have no outcome
        // yet; neither can produce the click this history serves.
        if (!canProduceClick || job.State is not (DownloadJobState.Done or DownloadJobState.Failed))
            return;

        var now = clock.GetUtcNow();
        PurgeExpired(now);
        if (entries.ContainsKey(job.Id)) return; // first terminal snapshot wins

        entries[job.Id] = new Entry(
            job.State, job.State == DownloadJobState.Failed ? job : null, now);
        order.Enqueue(job.Id);
        while (entries.Count > MaxEntries && order.TryDequeue(out var oldest))
            entries.Remove(oldest);
    }

    public bool TryGet(string id, out DownloadJobState state, out DownloadJobSnapshot? failure)
    {
        PurgeExpired(clock.GetUtcNow());
        if (entries.TryGetValue(id, out var entry))
        {
            state = entry.State;
            failure = entry.Failure;
            return true;
        }

        state = default;
        failure = null;
        return false;
    }

    private void PurgeExpired(DateTimeOffset now)
    {
        if (entries.Count == 0) return;
        var cutoff = now - Lifetime;
        var expired = entries
            .Where(entry => entry.Value.RecordedAt <= cutoff)
            .Select(entry => entry.Key)
            .ToArray();
        if (expired.Length == 0) return;
        foreach (var id in expired)
            entries.Remove(id);
        // Expire the eviction queue together with the dictionary: ids left
        // behind here would later evict a newer entry re-recorded under the
        // same id. Rebuild the queue from the surviving entries, oldest first.
        order.Clear();
        foreach (var entry in entries.OrderBy(entry => entry.Value.RecordedAt))
            order.Enqueue(entry.Key);
    }
}
