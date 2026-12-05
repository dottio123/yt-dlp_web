namespace yt_dlp_web.Services;

using System.Text;
using System.Text.RegularExpressions;

public static class DownloadZipHelper
{
    // yt-dlp job token: yyyyMMdd_HHmmss_ + 8 lowercase hex chars (24 chars total).
    private static readonly Regex TokenRegex = new(
        @"^\d{8}_\d{6}_[0-9a-f]{8}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsValidToken(string? token) =>
        !string.IsNullOrEmpty(token) && TokenRegex.IsMatch(token);

    public static DownloadGroup? FindGroup(IReadOnlyList<DownloadGroup> groups, string token) =>
        groups.FirstOrDefault(g => g.Token == token);

    // Replace characters unsafe for a zip entry / file name with '_'.
    // Windows forbids: <>:"/\|?* and control chars; also trim spaces/dots.
    private static readonly char[] InvalidFileNameChars =
        Path.GetInvalidFileNameChars();

    public static string SanitizeFileName(string title)
    {
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        var sb = new StringBuilder(title.Length);
        foreach (var c in title)
        {
            if (c < 32 || InvalidFileNameChars.Contains(c))
                sb.Append('_');
            else
                sb.Append(c);
        }

        var result = sb.ToString().Trim(' ', '.');
        if (string.IsNullOrEmpty(result) || result == "." || result == "..")
            return string.Empty;
        return result;
    }
}
