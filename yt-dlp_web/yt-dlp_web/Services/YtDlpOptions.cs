namespace yt_dlp_web.Services;

public sealed class YtDlpOptions
{
    public const string SectionName = "YtDlp";

    public string? ExecutablePath { get; set; }
    public string? DenoPath { get; set; }
    public int TimeoutMinutes { get; set; } = 180;
    public int MaxConcurrentDownloads { get; set; } = 4;
    public int DisconnectGraceSeconds { get; set; } = 30;
    public int CookieIdleHours { get; set; } = 24;
    public int MaxCookieBrowsers { get; set; } = 50;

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
