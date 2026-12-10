namespace yt_dlp_web.Tests;

using yt_dlp_web.Services;

public class DownloadStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly DownloadStore _store;

    public DownloadStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "yt-dlp_test_" + Guid.NewGuid().ToString("N"));
        _store = new DownloadStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, true);
        }
    }

    [Fact]
    public void TryResolve_PlainName_ReturnsPathInsideRoot()
    {
        var resolved = _store.TryResolve("video.mp4", out var fullPath);
        Assert.True(resolved);
        Assert.Equal(Path.Combine(_tempDir, "video.mp4"), fullPath);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../downloads_old/x.mp4")]
    [InlineData("sub/x.mp4")]
    public void TryResolve_RejectsTraversalAndSubpaths(string name)
    {
        var resolved = _store.TryResolve(name, out _);
        Assert.False(resolved);
    }

    [Fact]
    public void TryResolve_RejectsSiblingFolderWithSamePrefix()
    {
        var siblingPath = "../downloads_old";
        var resolved = _store.TryResolve(siblingPath, out _);
        Assert.False(resolved);
    }

    [Fact]
    public void TryResolve_RejectsAbsolutePath()
    {
        var absPath = Path.Combine(Path.GetTempPath(), "x.mp4");
        var resolved = _store.TryResolve(absPath, out _);
        Assert.False(resolved);
    }

    [Theory]
    [InlineData("a%41b.mp4")]
    [InlineData("50% off #1?.mp4")]
    [InlineData("Ünïcødé – title.webm")]
    public void TryResolve_AcceptsUnusualButValidNames(string name)
    {
        if (OperatingSystem.IsWindows() && name.Contains('?'))
            return;

        var resolved = _store.TryResolve(name, out var fullPath);
        Assert.True(resolved);
        Assert.Equal(name, Path.GetFileName(fullPath));
    }

    [SymlinkFact]
    public void TryResolve_RejectsSymlinkWhereSupported()
    {
        var target = Path.Combine(_tempDir, "target.mp4");
        var link = Path.Combine(_tempDir, "link.mp4");
        File.WriteAllText(target, "content");
        File.CreateSymbolicLink(link, target);
        Assert.False(_store.TryResolve("link.mp4", out _));
    }

    [Fact]
    public void Delete_InvalidName_ReturnsFalseAndDeletesNothing()
    {
        var keepFile = Path.Combine(_tempDir, "keep.mp4");
        File.WriteAllText(keepFile, "content");

        var deleted = _store.Delete("../keep.mp4");
        Assert.False(deleted);
        Assert.True(File.Exists(keepFile));
    }

    [Fact]
    public void DeleteRegularFile_RejectsTraversalAndDeletesNothing()
    {
        var keepFile = Path.Combine(_tempDir, "keep.mp4");
        File.WriteAllText(keepFile, "content");

        Assert.False(_store.DeleteRegularFile("../keep.mp4"));
        Assert.True(File.Exists(keepFile));
    }

    [Fact]
    public void DeleteRegularFile_RejectsDirectory()
    {
        Directory.CreateDirectory(Path.Combine(_tempDir, "folder"));

        Assert.False(_store.DeleteRegularFile("folder"));
        Assert.True(Directory.Exists(Path.Combine(_tempDir, "folder")));
    }

    [SymlinkFact]
    public void DeleteRegularFile_RejectsSymlinkWhereSupported()
    {
        var target = Path.Combine(_tempDir, "target.mp4");
        var link = Path.Combine(_tempDir, "link.mp4");
        File.WriteAllText(target, "content");
        File.CreateSymbolicLink(link, target);

        Assert.False(_store.DeleteRegularFile("link.mp4"));
        Assert.True(File.Exists(target));
        Assert.True(File.Exists(link));
    }

    [SymlinkFact]
    public void DeleteAndDeleteAll_RejectReparsePoints()
    {
        var target = Path.Combine(Path.GetTempPath(), "yt-dlp_link_target_" + Guid.NewGuid().ToString("N"));
        var link = Path.Combine(_tempDir, "link.mp4");
        File.WriteAllText(target, "content");
        File.CreateSymbolicLink(link, target);

        Assert.False(_store.Delete("link.mp4"));
        Assert.Equal(0, _store.DeleteAll());
        Assert.True(File.Exists(target));
        Assert.True(File.GetAttributes(link).HasFlag(FileAttributes.ReparsePoint));
        File.Delete(target);
    }

    [Fact]
    public void List_ReturnsNewestFirstWithEscapedDownloadUrl()
    {
        var olderFile = Path.Combine(_tempDir, "older.mp4");
        var newerFile = Path.Combine(_tempDir, "a b.mp4");

        File.WriteAllText(olderFile, "older");
        File.WriteAllText(newerFile, "newer");

        File.SetLastWriteTime(olderFile, DateTime.Now.AddMinutes(-10));
        File.SetLastWriteTime(newerFile, DateTime.Now);

        var list = _store.List();
        Assert.Equal(2, list.Count);
        Assert.Equal("a b.mp4", list[0].Name);
        Assert.Equal("download/a%20b.mp4", list[0].DownloadUrl);
        Assert.Equal("older.mp4", list[1].Name);
        Assert.Equal("download/older.mp4", list[1].DownloadUrl);
    }
}

/// <summary>
/// A test whose fixture is a symbolic link. Capability is probed once in the
/// temp directory: hosts that can create a link (including Windows with
/// privilege or Developer Mode) run the assertions, while known unsupported
/// cases (denied privilege, or a filesystem/OS without symlink support)
/// report the test as skipped instead of passing with no assertions. Any
/// other probe or fixture error propagates and fails rather than being
/// swallowed; the Docker (Linux) test job exercises the assertions.
/// </summary>
public sealed class SymlinkFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> s_canCreateSymlink = new(ProbeCanCreateSymlink);

    public SymlinkFactAttribute()
    {
        if (!s_canCreateSymlink.Value)
            Skip = "Requires creating a symbolic link, which this environment does not permit (for example, Windows without privilege or Developer Mode). Run with the repository's Docker test command.";
    }

    private static bool ProbeCanCreateSymlink()
    {
        var directory = Path.Combine(Path.GetTempPath(), "yt-dlp_symlink_probe_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            var target = Path.Combine(directory, "target");
            var link = Path.Combine(directory, "link");
            File.WriteAllText(target, "content");
            File.CreateSymbolicLink(link, target);
            return File.Exists(link);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
        finally
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
