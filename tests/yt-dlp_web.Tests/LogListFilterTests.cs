using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class LogListFilterTests
{
    private static LogEntry Entry(string type, string message, string? related = null,
        string? fileName = null, string? ip = null, DateTime? ts = null) => new()
        {
            Type = type,
            Message = message,
            RelatedType = related,
            FileName = fileName,
            ClientIp = ip,
            Timestamp = ts ?? new DateTime(2026, 1, 15, 14, 2, 0)
        };

    private static List<LogEntry> Sample() =>
    [
        Entry("Download", "Downloaded: a.mp4", fileName: "a.mp4", ip: "1.1.1.1", ts: new DateTime(2026, 1, 15, 10, 0, 0)),
        Entry("Error", "thumb failed", related: "Download", ts: new DateTime(2026, 1, 15, 11, 0, 0)),
        Entry("Info", "cleanup complete", related: "Download", ts: new DateTime(2026, 1, 15, 12, 0, 0)),
        Entry("Warning", "slow disk", related: "Download", ts: new DateTime(2026, 1, 15, 12, 30, 0)),
        Entry("Update", "✓ Update successful: yt-dlp", ts: new DateTime(2026, 1, 15, 13, 0, 0)),
        Entry("Error", "update exploded", related: "Update", ts: new DateTime(2026, 1, 15, 14, 0, 0)),
        Entry("Error", "mystery failure", ip: "2.2.2.2", ts: new DateTime(2026, 1, 15, 15, 0, 0)),
        Entry("Info", "general note", ts: new DateTime(2026, 1, 15, 16, 0, 0))
    ];

    // Categories overlap: the Download-related and Update-related errors in
    // Sample() count under both their related tab and Errors, exactly as the
    // per-tab CountsFor checks did before the single-pass TabCountsFor.
    [Fact]
    public void TabCountsFor_MatchesCategoryCountsInOnePass() =>
        Assert.Equal(new LogListFilter.LogTabCounts(8, 4, 2, 3), LogListFilter.TabCountsFor(Sample()));

    [Fact]
    public void TabCountsFor_EmptySetIsAllZero() =>
        Assert.Equal(new LogListFilter.LogTabCounts(0, 0, 0, 0), LogListFilter.TabCountsFor([]));

    [Fact]
    public void TabCountsFor_SearchIndependentAndCappedSet()
    {
        // Tab counts derive from the capped log set alone; search text is not
        // an input, so a filtered view cannot change them.
        var logs = Enumerable.Range(0, LogListFilter.MaxEntries)
            .Select(i => Entry(i % 2 == 0 ? "Download" : "Error", $"m{i}"))
            .ToList();

        var counts = LogListFilter.TabCountsFor(logs);

        Assert.Equal(LogListFilter.MaxEntries, counts.All);
        Assert.Equal(LogListFilter.MaxEntries / 2, counts.Download);
        Assert.Equal(0, counts.Update);
        Assert.Equal(LogListFilter.MaxEntries / 2, counts.Error);
    }

    [Fact]
    public void Apply_FiltersByCategoryNewestFirst()
    {
        var errors = LogListFilter.Apply(Sample(), "error", null);
        Assert.Equal(["mystery failure", "update exploded", "thumb failed"], errors.Select(e => e.Message));

        var downloads = LogListFilter.Apply(Sample(), "download", "");
        Assert.Equal(4, downloads.Count);
        Assert.Equal("slow disk", downloads[0].Message);
    }

    [Theory]
    [InlineData("THUMB")]
    [InlineData("a.mp4")]
    [InlineData("2.2.2.2")]
    [InlineData("error")]
    [InlineData("update")]
    [InlineData("  mystery  ")]
    public void MatchesSearch_MatchesMessageTypeRelatedFileAndIp(string term) =>
        Assert.Contains(Sample(), e => LogListFilter.MatchesSearch(e, term) && term.Trim().ToLowerInvariant() switch
        {
            "thumb" => e.Message == "thumb failed",
            "a.mp4" => e.FileName == "a.mp4",
            "2.2.2.2" => e.ClientIp == "2.2.2.2",
            "error" => e.Type == "Error",
            "update" => e.RelatedType == "Update" || e.Type == "Update",
            "mystery" => e.Message == "mystery failure",
            _ => false
        });

    [Fact]
    public void MatchesSearch_EmptyOrNoMatch()
    {
        var entry = Entry("Info", "hello");
        Assert.True(LogListFilter.MatchesSearch(entry, null));
        Assert.True(LogListFilter.MatchesSearch(entry, "  "));
        Assert.False(LogListFilter.MatchesSearch(entry, "absent"));
        Assert.False(LogListFilter.MatchesSearch(Entry("Info", "x"), "absent"));
    }

    [Fact]
    public void Apply_CombinesCategoryAndSearch()
    {
        var result = LogListFilter.Apply(Sample(), "download", "failed");
        Assert.Equal(["thumb failed"], result.Select(e => e.Message));
    }

    [Theory]
    [InlineData(199, false)]
    [InlineData(200, true)]
    [InlineData(201, true)]
    public void TakeLatest_AtCapBoundaries(int count, bool expectedAtCap)
    {
        var logs = Enumerable.Range(0, count).Select(i => Entry("Info", $"m{i}")).ToList();

        var (entries, atCap) = LogListFilter.TakeLatest(logs);

        Assert.Equal(expectedAtCap, atCap);
        Assert.Equal(Math.Min(count, LogListFilter.MaxEntries), entries.Count);
        if (count > LogListFilter.MaxEntries)
        {
            Assert.Equal("m1", entries[0].Message);
            Assert.Equal($"m{count - 1}", entries[^1].Message);
        }
    }

    [Fact]
    public void FormatTimestamp_LabelsLocalOffset()
    {
        var eastern = FindEasternZone();
        Assert.Equal("2026-01-15 14:02:00 -05:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 1, 15, 14, 2, 0), eastern));
        Assert.Equal("2026-07-15 14:02:00 -04:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 7, 15, 14, 2, 0), eastern));
        Assert.Equal("2026-01-15 14:02:00 +00:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 1, 15, 14, 2, 0), TimeZoneInfo.Utc));
    }

    [Fact]
    public void FormatTimestamp_UtcFallBackHour_LabelsEachEntrysOwnOffset()
    {
        var eastern = FindEasternZone();

        // Both instants are 01:30 Eastern wall time on fall-back day, with different offsets.
        Assert.Equal("2026-11-01 01:30:00 -04:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 11, 1, 5, 30, 0, DateTimeKind.Utc), eastern));
        Assert.Equal("2026-11-01 01:30:00 -05:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 11, 1, 6, 30, 0, DateTimeKind.Utc), eastern));
    }

    [Fact]
    public void FormatTimestamp_LegacyAmbiguousWallTime_ShowsZoneNameWithoutOffset()
    {
        var eastern = FindEasternZone();
        var legacy = new DateTime(2026, 11, 1, 1, 30, 0, DateTimeKind.Unspecified);

        var formatted = LogListFilter.FormatTimestamp(legacy, eastern);

        Assert.Equal($"2026-11-01 01:30:00 {eastern.StandardName}", formatted);
        Assert.DoesNotContain("-04:00", formatted);
        Assert.DoesNotContain("-05:00", formatted);

        // Unambiguous legacy wall time right after the repeated hour still gets its offset.
        Assert.Equal("2026-11-01 02:30:00 -05:00",
            LogListFilter.FormatTimestamp(new DateTime(2026, 11, 1, 2, 30, 0, DateTimeKind.Unspecified), eastern));
    }

    private static TimeZoneInfo FindEasternZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        }
    }
}
