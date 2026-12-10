namespace yt_dlp_web.Services;

public sealed class YtDlpOptions
{
    public const string SectionName = "YtDlp";

    public string? ExecutablePath { get; set; }
    public string? DenoPath { get; set; }
    public string? FfprobePath { get; set; }
    public bool AllowPrivateNetworkUrls { get; set; }
    public int TimeoutMinutes { get; set; } = 180;
    public int MaxConcurrentDownloads { get; set; } = 4;
    public int DisconnectGraceSeconds { get; set; } = 30;
    public int CircuitRetentionMinutes { get; set; } = 30;
    public int EffectiveCircuitRetentionMinutes => Math.Max(3, CircuitRetentionMinutes);
    public int CookieIdleHours { get; set; } = 24;
    public int MaxCookieBrowsers { get; set; } = 50;
    public int DownloadRetentionDays { get; set; }
    public int MaxDownloadsSizeGB { get; set; }
    public int MinFreeDiskMB { get; set; } = 500;
    public int CleanupIntervalMinutes { get; set; } = 60;

    public string ResolveExecutablePath()
    {
        if (!string.IsNullOrWhiteSpace(ExecutablePath))
        {
            return ExecutablePath;
        }

        if (OperatingSystem.IsWindows())
        {
            return Path.Combine(AppContext.BaseDirectory, "tools", "yt-dlp.exe");
        }

        return "/usr/local/bin/yt-dlp";
    }
}
