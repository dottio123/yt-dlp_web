namespace yt_dlp_web.Services;

public sealed class CookieSweepService(CookieStore store, ILogger<CookieSweepService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        bool previousFailure = false;
        do
        {
            bool failed;
            try
            {
                failed = !store.Sweep();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failed = true;
            }
            if (failed && previousFailure)
                logger.LogWarning("Cookie cleanup failed on consecutive sweeps.");
            previousFailure = failed;
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
