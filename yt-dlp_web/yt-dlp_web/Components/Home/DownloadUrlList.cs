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

    /// <summary>Returns a user-facing batch error, or null when the box can be submitted.</summary>
    public static string? Error(string? value)
    {
        var urls = Parse(value);
        if (urls.Count == 0) return null;
        if (urls.Count > MaxUrls)
            return $"Add at most {MaxUrls} links per batch ({urls.Count} entered).";

        for (var i = 0; i < urls.Count; i++)
            if (!IsHttpUrl(urls[i]))
                return $"Line {i + 1} isn't a valid http(s) link.";
        return null;
    }
}
