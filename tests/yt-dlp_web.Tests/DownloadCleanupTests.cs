namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class DownloadCleanupTests
{
    private static readonly DateTime Now = new(2026, 1, 20, 12, 0, 0, DateTimeKind.Local);

    [Fact]
    public void SelectFiles_DeletesExpiredAndOldestOverCap_SkipsActiveAndRecent()
    {
        var files = new[]
        {
            Info("expired.mp4", 10, Now.AddDays(-5)),
            Info("oldest.mp4", 700_000_000, Now.AddDays(-2)),
            Info("active_abc123.mp4", 700_000_000, Now.AddDays(-2)),
            Info("recent.mp4", 700_000_000, Now.AddMinutes(-5)),
            Info("newest.mp4", 700_000_000, Now.AddDays(-1))
        };

        var selected = DownloadCleanupSelector.SelectFiles(files, Now, 3, 1, new[] { "abc123" });

        Assert.Equal(new[] { "expired.mp4", "oldest.mp4", "newest.mp4" }, selected.Select(file => file.Name));
    }

    [Fact]
    public void SelectFiles_ZeroSettingsDoesNothing()
    {
        Assert.Empty(DownloadCleanupSelector.SelectFiles(
            new[] { Info("old.mp4", 10, Now.AddYears(-1)) }, Now, 0, 0, Array.Empty<string>()));
    }

    [Fact]
    public void SelectFiles_StopsOnceTotalIsUnderCap()
    {
        var files = new[]
        {
            Info("oldest.mp4", 200_000_000, Now.AddDays(-2)),
            Info("newer.mp4", 900_000_000, Now.AddDays(-1))
        };

        var selected = DownloadCleanupSelector.SelectFiles(files, Now, 0, 1, Array.Empty<string>());

        Assert.Equal(new[] { "oldest.mp4" }, selected.Select(file => file.Name));
    }

    [Fact]
    public void DiskSpaceGuard_FormatsFailureAndAllowsEnoughSpaceOrDisabled()
    {
        Assert.Equal("Not enough free disk space on the server (499 MB free, 500 MB required).",
            DiskSpaceGuard.GetErrorMessage(499L * 1024 * 1024, 500));
        Assert.Null(DiskSpaceGuard.GetErrorMessage(500L * 1024 * 1024, 500));
        Assert.Null(DiskSpaceGuard.GetErrorMessage(0, 0));
    }

    private static DownloadFileInfo Info(string name, long size, DateTime modified) =>
        new(name, size, modified, string.Empty);
}
