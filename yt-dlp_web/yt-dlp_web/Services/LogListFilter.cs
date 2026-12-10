namespace yt_dlp_web.Services;

/// <summary>Category/search filtering, tab counts, cap handling, and timestamp formatting for the Logs page.</summary>
public static class LogListFilter
{
    public const int MaxEntries = 200;

    public static bool MatchesCategory(LogEntry entry, string? filter) => filter switch
    {
        "download" => entry.Type == "Download" || (entry.RelatedType == "Download" && entry.Type is "Error" or "Info" or "Warning"),
        "update" => entry.Type == "Update" || (entry.Type == "Error" && entry.RelatedType == "Update"),
        "error" => entry.Type == "Error",
        _ => true
    };

    public static bool MatchesSearch(LogEntry entry, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        var term = search.Trim();
        return Contains(entry.Message, term)
            || Contains(entry.Type, term)
            || Contains(entry.RelatedType, term)
            || Contains(entry.FileName, term)
            || Contains(entry.ClientIp, term);
    }

    public static List<LogEntry> Apply(IEnumerable<LogEntry> logs, string? filter, string? search) =>
        logs.Where(l => MatchesCategory(l, filter) && MatchesSearch(l, search))
            .OrderByDescending(l => l.Timestamp)
            .ToList();

    /// <summary>Tab counts for a log set, based on the categories alone (search does not change tab counts).</summary>
    public sealed record LogTabCounts(int All, int Download, int Update, int Error);

    /// <summary>
    /// Counts every tab in a single pass over <paramref name="logs"/>. Categories
    /// overlap (e.g. a Download-related error counts under both Downloads and
    /// Errors), so each tab is matched independently, as <see cref="MatchesCategory"/> defines it.
    /// </summary>
    public static LogTabCounts TabCountsFor(IEnumerable<LogEntry> logs)
    {
        var all = 0;
        var download = 0;
        var update = 0;
        var error = 0;
        foreach (var entry in logs)
        {
            all++;
            if (MatchesCategory(entry, "download")) download++;
            if (MatchesCategory(entry, "update")) update++;
            if (MatchesCategory(entry, "error")) error++;
        }

        return new LogTabCounts(all, download, update, error);
    }

    /// <summary>
    /// Takes the latest <paramref name="maxEntries"/> entries. Callers fetch one extra
    /// entry. <c>AtCap</c> is true when the loaded list reaches the cap, including
    /// exactly <paramref name="maxEntries"/> entries, so the cap notice can show then too.
    /// </summary>
    public static (List<LogEntry> Entries, bool AtCap) TakeLatest(
        IEnumerable<LogEntry> logs, int maxEntries = MaxEntries)
    {
        var list = logs.ToList();
        if (list.Count < maxEntries)
        {
            return (list, false);
        }

        return (list.TakeLast(maxEntries).ToList(), true);
    }

    /// <summary>
    /// Formats a log timestamp with its local UTC offset labelled, e.g. "2026-01-15 14:02:00 -05:00".
    /// New entries are stored in UTC, so their offset is computed from the entry's own instant
    /// (fall-back repeats label correctly). Legacy entries stored as offset-less local wall times
    /// keep a guessed-free label: ambiguous/invalid wall times in <paramref name="timeZone"/>
    /// show the zone name instead of an offset.
    /// </summary>
    public static string FormatTimestamp(DateTime timestamp, TimeZoneInfo? timeZone = null)
    {
        timeZone ??= TimeZoneInfo.Local;

        if (timestamp.Kind == DateTimeKind.Utc)
        {
            var localWall = TimeZoneInfo.ConvertTimeFromUtc(timestamp, timeZone);
            return FormatWithOffset(localWall, timeZone.GetUtcOffset(timestamp));
        }

        if (timestamp.Kind == DateTimeKind.Local
            && timeZone.Id == TimeZoneInfo.Local.Id
            && (timeZone.IsAmbiguousTime(timestamp) || timeZone.IsInvalidTime(timestamp)))
        {
            return FormatWithZoneName(timestamp, timeZone);
        }

        if (timestamp.Kind == DateTimeKind.Unspecified
            && (timeZone.IsAmbiguousTime(timestamp) || timeZone.IsInvalidTime(timestamp)))
        {
            return FormatWithZoneName(timestamp, timeZone);
        }

        // Unambiguous wall time (or a Local instant): use the offset for that moment.
        DateTime wall;
        TimeSpan offset;
        if (timestamp.Kind == DateTimeKind.Local)
        {
            var utc = timestamp.ToUniversalTime();
            wall = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
            offset = timeZone.GetUtcOffset(utc);
        }
        else
        {
            wall = DateTime.SpecifyKind(timestamp, DateTimeKind.Unspecified);
            offset = timeZone.GetUtcOffset(wall);
        }

        return FormatWithOffset(wall, offset);
    }

    private static string FormatWithOffset(DateTime wall, TimeSpan offset) =>
        new DateTimeOffset(DateTime.SpecifyKind(wall, DateTimeKind.Unspecified), offset)
            .ToString("yyyy-MM-dd HH:mm:ss zzz");

    private static string FormatWithZoneName(DateTime wall, TimeZoneInfo timeZone) =>
        $"{wall:yyyy-MM-dd HH:mm:ss} {timeZone.StandardName}";

    private static bool Contains(string? value, string term) =>
        !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
