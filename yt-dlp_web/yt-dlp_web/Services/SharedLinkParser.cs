namespace yt_dlp_web.Services;

/// <summary>
/// Extracts the first absolute http/https link from a share target's <c>url</c> (or, falling back,
/// its <c>text</c>). Pure and static: no I/O, no state, safe to call from any component.
/// </summary>
public static class SharedLinkParser
{
    private const int MaxLength = 2048;
    private static readonly char[] TrailingPunctuation = ").,!?\"'".ToCharArray();

    /// <summary>
    /// Returns the first absolute http/https link found in <paramref name="url"/>, else in
    /// <paramref name="text"/>, with trailing punctuation trimmed. Returns null when there is no
    /// usable link, or when both inputs are whitespace-only or exceed <see cref="MaxLength"/>
    /// characters. Only http/https schemes are accepted.
    /// </summary>
    public static string? Extract(string? url, string? text)
    {
        // url first, else text — even when url is non-blank but has no usable link, or is too long.
        var link = TryExtract(url);
        if (link is not null)
            return link;
        return TryExtract(text);
    }

    private static string? TryExtract(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Length > MaxLength)
            return null;

        var match = LinkRegex.Match(source);
        if (!match.Success)
            return null;

        var link = match.Value.TrimEnd(TrailingPunctuation);
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https"))
        {
            return null;
        }

        return link;
    }

    // Matches an absolute http/https URL up to the first whitespace or angle/quote bracket.
    private static readonly System.Text.RegularExpressions.Regex LinkRegex = new(
        @"https?://[^\s<>""]+",
        System.Text.RegularExpressions.RegexOptions.Compiled);
}
