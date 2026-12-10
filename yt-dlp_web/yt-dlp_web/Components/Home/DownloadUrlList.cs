namespace yt_dlp_web.Components.Home;

/// <summary>Normalizes the multi-line URL box and validates the batch before it is admitted.</summary>
public static class DownloadUrlList
{
    public const int MaxUrls = 25;

    public static IReadOnlyList<string> Parse(string? value) =>
        string.IsNullOrEmpty(value)
            ? Array.Empty<string>()
            : value.Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToArray();

    public static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    /// <summary>URLs, counter label and batch error derived together from a single parse.</summary>
    public sealed record Analysis(IReadOnlyList<string> Urls, string? CountLabel, string? Error);

    /// <summary>
    /// Parses the box once and derives the URLs, counter label and batch error from that
    /// one list, so render, preview and submit reuse a single derivation per text update.
    /// </summary>
    public static Analysis Analyze(string? value)
    {
        var urls = Parse(value);
        return new Analysis(urls, CountLabel(urls), Error(urls));
    }

    /// <summary>Batch counter for the URL box; shown only once a second link is entered.</summary>
    public static string? CountLabel(string? value) => CountLabel(Parse(value));

    public static string? CountLabel(IReadOnlyList<string> urls) =>
        urls.Count >= 2 ? $"{urls.Count} of {MaxUrls} links" : null;

    /// <summary>Pastes clipboard text into the box, on its own line when the box already has text.</summary>
    public static string MergePastedText(string? current, string? pasted)
    {
        if (string.IsNullOrEmpty(pasted)) return current ?? string.Empty;
        var trimmed = pasted.Trim();
        if (string.IsNullOrWhiteSpace(current)) return trimmed;
        return $"{current.TrimEnd()}\n{trimmed}";
    }

    /// <summary>Returns a user-facing batch error, or null when the box can be submitted.</summary>
    public static string? Error(string? value) => Error(Parse(value));

    public static string? Error(IReadOnlyList<string> urls)
    {
        if (urls.Count == 0) return null;
        if (urls.Count > MaxUrls)
            return $"Add at most {MaxUrls} links per batch ({urls.Count} entered).";

        for (var i = 0; i < urls.Count; i++)
            if (!IsHttpUrl(urls[i]))
                return $"Line {i + 1} isn't a valid http(s) link.";
        return null;
    }
}
