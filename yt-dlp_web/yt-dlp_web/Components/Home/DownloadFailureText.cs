namespace yt_dlp_web.Components.Home;

/// <summary>Names the failing item in a batch error; single-URL failures keep the plain message.</summary>
public static class DownloadFailureText
{
    public static string For(bool isBatch, string? title, string? url, string message)
    {
        if (!isBatch) return message;

        var label = !string.IsNullOrWhiteSpace(title) ? title : url;
        return string.IsNullOrWhiteSpace(label) ? message : $"{label} — {message}";
    }
}
