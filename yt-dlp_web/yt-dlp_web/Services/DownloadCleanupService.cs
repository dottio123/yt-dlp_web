namespace yt_dlp_web.Services;

using Microsoft.Extensions.Options;

public static class DownloadCleanupSelector
{
    public static IReadOnlyList<DownloadFileInfo> SelectFiles(
        IReadOnlyList<DownloadFileInfo> files, DateTime now, int retentionDays, int maxSizeGB, IReadOnlyCollection<string> activeTokens)
    {
        var selected = new List<DownloadFileInfo>();
        var eligible = files.Where(file => file.Modified <= now.AddMinutes(-10) &&
            !activeTokens.Any(token => file.Name.Contains($"_{token}.", StringComparison.Ordinal))).ToList();

        if (retentionDays > 0)
            selected.AddRange(eligible.Where(file => file.Modified < now.AddDays(-retentionDays)));

        if (maxSizeGB > 0)
        {
            var remaining = files.Sum(file => file.Size) - selected.Sum(file => file.Size);
            var cap = (long)maxSizeGB * 1024 * 1024 * 1024;
            foreach (var file in eligible.Except(selected).OrderBy(file => file.Modified))
            {
                if (remaining <= cap)
                    break;
                selected.Add(file);
                remaining -= file.Size;
            }
        }

        return selected;
    }
}

public static class DiskSpaceGuard
{
    public static string? GetErrorMessage(long freeBytes, int requiredMB)
    {
        if (requiredMB <= 0 || freeBytes >= (long)requiredMB * 1024 * 1024)
            return null;
        return $"Not enough free disk space on the server ({freeBytes / (1024 * 1024)} MB free, {requiredMB} MB required).";
    }
}

public sealed class DownloadCleanupService(
    IDownloadStore store,
    DownloadLimiter limiter,
    ILoggingService logger,
    IOptions<YtDlpOptions> options,
    ILogger<DownloadCleanupService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (settings.DownloadRetentionDays <= 0 && settings.MaxDownloadsSizeGB <= 0)
            return;

        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            Sweep();
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(Math.Max(5, settings.CleanupIntervalMinutes)), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private void Sweep()
    {
        try
        {
            var files = store.List();
            var selected = DownloadCleanupSelector.SelectFiles(files, DateTime.Now,
                options.Value.DownloadRetentionDays, options.Value.MaxDownloadsSizeGB, limiter.ActiveTokens);
            long bytes = 0;
            var count = 0;
            foreach (var file in selected)
            {
                if (store.DeleteRegularFile(file.Name))
                {
                    count++;
                    bytes += file.Size;
                }
                else
                {
                    logger.LogError($"Could not clean up download: {file.Name}", relatedType: "Download");
                }
            }
            if (count > 0)
                logger.LogInfo($"Download cleanup deleted {count} file(s), {bytes} bytes.", relatedType: "Download");
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Download cleanup sweep failed");
            logger.LogError($"Download cleanup sweep failed: {ex.Message}", relatedType: "Download");
        }
    }
}
