namespace yt_dlp_web.Services;

public static class HistoryPresentation
{
    public const string CheckingDetails = "Checking details\u2026";

    // Clean badges for one server file: type/container (and subtitle language),
    // never the tokened server file name.
    public static IReadOnlyList<string> FileBadges(string fileName)
    {
        var ext = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
        var badges = new List<string>();

        if (MediaFileTypes.IsVideo(fileName)) badges.Add("Video");
        else if (MediaFileTypes.IsAudio(fileName)) badges.Add("Audio");
        else if (MediaFileTypes.IsImage(fileName)) badges.Add("Image");
        else if (MediaFileTypes.IsSubtitle(fileName)) badges.Add("Subtitles");
        else badges.Add("File");

        if (ext.Length > 0) badges.Add(ext);

        if (MediaFileTypes.IsSubtitle(fileName) && MediaFileTypes.SubtitleLanguage(fileName) is { } lang)
            badges.Add(lang);

        return badges;
    }

    public static string FileLabel(string fileName) => string.Join(" \u00b7 ", FileBadges(fileName));

    // Muted detail line under a group title. While a playable main file has not
    // been probed yet, show a readable placeholder instead of the raw job token.
    // Once probing finishes without details (or the main file is never probed),
    // fall back to the clean type/container label.
    public static string DetailLine(DownloadGroup group, string? detailsLine, bool probeCompleted)
    {
        if (!string.IsNullOrEmpty(detailsLine))
            return detailsLine;

        if (!probeCompleted && MediaFileTypes.IsPlayable(group.MainFile.Name))
            return CheckingDetails;

        return FileLabel(group.MainFile.Name);
    }

    public static IReadOnlyList<DownloadGroup> Filter(
        IReadOnlyList<DownloadGroup> groups, string? searchTerm, string? typeFilter, string? sortBy)
    {
        var result = groups.Where(g =>
        {
            var matchesSearch = string.IsNullOrWhiteSpace(searchTerm)
                || g.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || g.Files.Any(f => f.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));

            var matchesType = typeFilter is null or "All"
                || g.Files.Any(f => TypeMatches(f.Name, typeFilter));

            return matchesSearch && matchesType;
        });

        return sortBy switch
        {
            "Oldest" => result.OrderBy(g => g.Date).ToList(),
            "Largest" => result.OrderByDescending(g => g.TotalSize).ToList(),
            "Name" => result.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => result.OrderByDescending(g => g.Date).ToList(),
        };
    }

    private static bool TypeMatches(string fileName, string type) =>
        type switch
        {
            "Video" => MediaFileTypes.IsVideo(fileName),
            "Audio" => MediaFileTypes.IsAudio(fileName),
            "Image" => MediaFileTypes.IsImage(fileName),
            "Subtitles" => MediaFileTypes.IsSubtitle(fileName),
            _ => true,
        };
}
