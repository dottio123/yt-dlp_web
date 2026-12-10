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

    /// <summary>Count for a tab, based on the category alone (search does not change tab counts).</summary>
    public static int CountFor(IEnumerable<LogEntry> logs, string? filter) =>
        logs.Count(l => MatchesCategory(l, filter));

    /// <summary>
    /// Takes the latest <paramref name="maxEntries"/> entries. Callers fetch one extra
    /// entry so <c>Truncated</c> is true only when older entries were actually dropped.
    /// </summary>
    public static (List<LogEntry> Entries, bool Truncated) TakeLatest(
        IEnumerable<LogEntry> logs, int maxEntries = MaxEntries)
    {
        var list = logs.ToList();
        if (list.Count <= maxEntries)
        {
            return (list, false);
        }

        return (list.TakeLast(maxEntries).ToList(), true);
    }

    /// <summary>
    /// Formats a log timestamp with the local UTC offset labelled, e.g. "2026-01-15 14:02:00 -05:00".
    /// Log timestamps are stored as local wall-clock times (DateTimeOffset.Now.DateTime).
    /// </summary>
    public static string FormatTimestamp(DateTime timestamp, TimeZoneInfo? timeZone = null)
    {
        timeZone ??= TimeZoneInfo.Local;
        var offset = timeZone.GetUtcOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Unspecified));
        return new DateTimeOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Unspecified), offset)
            .ToString("yyyy-MM-dd HH:mm:ss zzz");
    }

    private static bool Contains(string? value, string term) =>
        !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
