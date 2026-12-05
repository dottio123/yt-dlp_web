namespace yt_dlp_web.Services;

using System.Text;
using System.Text.RegularExpressions;

public static class DownloadZipHelper
{
    // yt-dlp job token: yyyyMMdd_HHmmss_ + 8 lowercase hex chars (24 chars total).
    // \z (not $) so a trailing newline cannot match.
    private static readonly Regex TokenRegex = new(
        @"^\d{8}_\d{6}_[0-9a-f]{8}\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // OS-independent unsafe set: Windows forbidden chars <>:"/\|?* plus control chars.
    // Space is deliberately NOT here: ContentDispositionHeaderValue quotes the value,
    // so "My Show" stays "My Show.zip". Tab is already caught by c < 32.
    private static readonly HashSet<char> UnsafeFileNameChars = new()
    {
        '<', '>', ':', '"', '/', '\\', '|', '?', '*', ';'
    };

    public static bool IsValidToken(string? token) =>
        !string.IsNullOrEmpty(token) && TokenRegex.IsMatch(token);

    public static DownloadGroup? FindGroup(IReadOnlyList<DownloadGroup> groups, string token) =>
        groups.FirstOrDefault(g => g.Token == token);

    public static string SanitizeFileName(string title)
    {
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        var sb = new StringBuilder(title.Length);
        foreach (var c in title)
        {
            if (c < 32 || UnsafeFileNameChars.Contains(c))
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
