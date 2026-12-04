namespace yt_dlp_web.Services;

public sealed class CookieSweepService(CookieStore store, ILogger<CookieSweepService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                store.Sweep();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Could not sweep the cookie store.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
