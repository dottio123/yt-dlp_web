using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class UpdateServiceTests
{
    [Fact]
    public async Task RunUpdate_OneFailingStatusSubscriberDoesNotInterruptOthers()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "yt-dlp_update_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = new UpdateService(new LoggingService(logDir), NullLogger<UpdateService>.Instance,
                Options.Create(new YtDlpOptions { ExecutablePath = Path.Combine(logDir, "missing-yt-dlp") }));
            var notified = 0;
            service.StatusChanged += () => throw new InvalidOperationException("disposed subscriber");
            service.StatusChanged += () => notified++;

            var result = await service.RunUpdate();

            Assert.False(result.Success);
            Assert.Equal(1, notified);
        }
        finally
        {
            if (Directory.Exists(logDir)) Directory.Delete(logDir, recursive: true);
        }
    }

    [UnixProcessFact]
    public async Task RunUpdate_MissingExecutable_ReturnsFailure()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "yt-dlp_update_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var service = new UpdateService(new LoggingService(logDir), NullLogger<UpdateService>.Instance,
                Options.Create(new YtDlpOptions { ExecutablePath = Path.Combine(logDir, "missing-yt-dlp") }));
            var result = await service.RunUpdate();

            Assert.False(result.Success);
            Assert.Equal("yt-dlp executable not found", result.Message);
        }
        finally
        {
            if (Directory.Exists(logDir)) Directory.Delete(logDir, recursive: true);
        }
    }

    [UnixProcessFact]
    public async Task RunUpdate_ExecutesScript_ReportsUpToDate()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "yt-dlp_update_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(logDir);
        try
        {
            var script = Path.Combine(logDir, "yt-dlp");
            await File.WriteAllTextAsync(script, """
                #!/bin/sh
                if [ "$1" = "--version" ]; then echo "2026.11.20"; exit 0; fi
                if [ "$1" = "-U" ]; then echo "yt-dlp is up to date (2026.11.20)"; exit 0; fi
                exit 1
                """.ReplaceLineEndings("\n") + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            var service = new UpdateService(new LoggingService(logDir), NullLogger<UpdateService>.Instance,
                Options.Create(new YtDlpOptions { ExecutablePath = script }));
            var result = await service.RunUpdate();

            Assert.True(result.Success);
            Assert.Equal("yt-dlp is up to date", result.Message);
            Assert.True(result.AlreadyLatest);
            Assert.Equal("2026.11.20", service.Status.Version);
        }
        finally
        {
            if (Directory.Exists(logDir)) Directory.Delete(logDir, recursive: true);
        }
    }

    [UnixProcessFact]
    public async Task RunUpdate_ExecutesScript_ReportsUpdated()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "yt-dlp_update_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(logDir);
        try
        {
            var script = Path.Combine(logDir, "yt-dlp");
            await File.WriteAllTextAsync(script, """
                #!/bin/sh
                if [ "$1" = "--version" ]; then echo "2026.12.01"; exit 0; fi
                if [ "$1" = "-U" ]; then echo "Updated yt-dlp to 2026.12.01"; exit 0; fi
                exit 1
                """.ReplaceLineEndings("\n") + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            var service = new UpdateService(new LoggingService(logDir), NullLogger<UpdateService>.Instance,
                Options.Create(new YtDlpOptions { ExecutablePath = script }));
            var result = await service.RunUpdate();

            Assert.True(result.Success);
            Assert.Equal("yt-dlp updated successfully", result.Message);
            Assert.False(result.AlreadyLatest);
            Assert.Equal("2026.12.01", service.Status.Version);
        }
        finally
        {
            if (Directory.Exists(logDir)) Directory.Delete(logDir, recursive: true);
        }
    }

    [UnixProcessFact]
    public async Task RunUpdate_ExecutesScript_FailingExitCode_ReturnsFailure()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "yt-dlp_update_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(logDir);
        try
        {
            var script = Path.Combine(logDir, "yt-dlp");
            await File.WriteAllTextAsync(script, """
                #!/bin/sh
                if [ "$1" = "--version" ]; then echo "2026.11.20"; exit 0; fi
                echo "ERROR: network error" >&2
                exit 1
                """.ReplaceLineEndings("\n") + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            var service = new UpdateService(new LoggingService(logDir), NullLogger<UpdateService>.Instance,
                Options.Create(new YtDlpOptions { ExecutablePath = script }));
            var result = await service.RunUpdate();

            Assert.False(result.Success);
            Assert.Equal("exit code 1", result.Message);
        }
        finally
        {
            if (Directory.Exists(logDir)) Directory.Delete(logDir, recursive: true);
        }
    }
}
