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
}
