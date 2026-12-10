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
    // so "My Show" stays "My Show.zip". Tab and DEL are caught by c < 32 || c == 127
    // (Kestrel rejects raw DEL in headers).
    private static readonly HashSet<char> UnsafeFileNameChars = new()
    {
        '<', '>', ':', '"', '/', '\\', '|', '?', '*', ';'
    };

    // Cap for the multi-group POST /download-zip endpoint: bounds the token
    // list (and therefore the number of groups streamed into one response).
    public const int MaxTokenCount = 50;

    // Request-body cap for POST /download-zip: 50 tokens need well under
    // 2 KB, so 16 KB refuses oversize bodies before parsing (413).
    public const long MaxRequestBodyBytes = 16 * 1024;

    public static bool IsValidToken(string? token) =>
        !string.IsNullOrEmpty(token) && TokenRegex.IsMatch(token);

    // Validates a token list for POST /download-zip: non-empty, within the
    // cap, and every token well-formed (a traversal attempt such as
    // "../secret" fails the token regex). Duplicates collapse, order kept.
    public static bool TryValidateTokens(IReadOnlyList<string>? tokens, out IReadOnlyList<string> distinctTokens)
    {
        distinctTokens = Array.Empty<string>();
        if (tokens is null || tokens.Count == 0 || tokens.Count > MaxTokenCount)
            return false;
        if (tokens.Any(t => !IsValidToken(t)))
            return false;

        distinctTokens = tokens.Distinct(StringComparer.Ordinal).ToList();
        return true;
    }

    public static DownloadGroup? FindGroup(IReadOnlyList<DownloadGroup> groups, string token) =>
        groups.FirstOrDefault(g => g.Token == token);

    // Resolves every token to its group; all-or-nothing so the caller can
    // answer 404 before any zip bytes are written (no partial zip).
    // Non-null group tokens are indexed once (first group wins for a token),
    // then tokens are resolved in request order.
    public static bool TryFindGroups(
        IReadOnlyList<DownloadGroup> groups, IReadOnlyList<string> tokens, out IReadOnlyList<DownloadGroup> found)
    {
        found = Array.Empty<DownloadGroup>();

        var byToken = new Dictionary<string, DownloadGroup>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            if (group.Token is not null)
                byToken.TryAdd(group.Token, group);
        }

        var resolved = new List<DownloadGroup>(tokens.Count);
        foreach (var token in tokens)
        {
            if (token is null || !byToken.TryGetValue(token, out var group))
                return false;
            resolved.Add(group);
        }

        found = resolved;
        return true;
    }

    // (ASCII fallback, UTF-8) zip file names for Content-Disposition: mirrors
    // the GET /download-zip/{token} handling -- ASCII-only fallback for old
    // clients, UTF-8 name preserves non-ASCII titles Kestrel rejects raw.
    public static (string FallbackFileName, string Utf8FileName) ZipFileNames(string? title, string? token)
    {
        var plain = title ?? string.Empty;
        var asciiFallback = new string(plain.Select(c => c < 128 ? c : '_').ToArray());
        var fallback = SanitizeFileName(asciiFallback);
        if (string.IsNullOrEmpty(fallback))
            fallback = !string.IsNullOrEmpty(token) ? $"download_{token}" : "downloads";
        var utf8Name = SanitizeFileName(plain);
        if (string.IsNullOrEmpty(utf8Name))
            utf8Name = fallback;
        return (fallback + ".zip", utf8Name + ".zip");
    }

    public static string SanitizeFileName(string title)
    {
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        var sb = new StringBuilder(title.Length);
        foreach (var c in title)
        {
            if (c < 32 || c == 127 || UnsafeFileNameChars.Contains(c))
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
