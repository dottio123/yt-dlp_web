namespace yt_dlp_web.Services;

/// <summary>
/// Chooses what a download row shows: the finished file name, then the media title once
/// yt-dlp reports it, then the submitted URL while it is still unknown.
/// </summary>
public static class DownloadJobDisplay
{
    public const string Fallback = "Download";

    public static string Title(DownloadJobState state, string? title, string? url, string? fileName)
    {
        if (state == DownloadJobState.Done && !string.IsNullOrWhiteSpace(fileName))
            return Path.GetFileName(fileName);

        if (!string.IsNullOrWhiteSpace(title))
            return title.Trim();

        return string.IsNullOrWhiteSpace(url) ? Fallback : url;
    }

    public static string Tooltip(string? title, string? url) =>
        string.IsNullOrWhiteSpace(url) ? title?.Trim() ?? Fallback : url;
}
