using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class UpdateStatusTests
{
    [Theory]
    [InlineData("2026.11.20\n", "2026.11.20")]
    [InlineData("\n  2026.11.20  \nextra output", "2026.11.20")]
    [InlineData("\n", null)]
    public void ParseVersionOutputReturnsFirstNonEmptyLine(string output, string? expected)
    {
        Assert.Equal(expected, UpdateStatusFormatter.ParseVersionOutput(output));
    }

    [Fact]
    public void FormatShowsVersionAndLastUpdateState()
    {
        var now = new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("yt-dlp 2026.11.20 · not yet updated", UpdateStatusFormatter.Format(new("2026.11.20", null, null, null), now));
        Assert.Equal("yt-dlp 2026.11.20 · updated 3 h ago", UpdateStatusFormatter.Format(new("2026.11.20", now.AddHours(-3), "updated", null), now));
        Assert.Equal("yt-dlp 2026.11.20 · checked 3 h ago", UpdateStatusFormatter.Format(new("2026.11.20", now.AddHours(-3), "already up to date", null), now));
        Assert.Equal("yt-dlp 2026.11.20 · last update failed: exit code 1", UpdateStatusFormatter.Format(new("2026.11.20", now.AddHours(-3), "failed", "exit code 1"), now));
    }
}
