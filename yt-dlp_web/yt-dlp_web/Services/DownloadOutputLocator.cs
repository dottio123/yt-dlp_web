namespace yt_dlp_web.Services;

public sealed record LocatedOutputs(string? MediaPath, string? ThumbnailPath, IReadOnlyList<string> SubtitlePaths);

public static class DownloadOutputLocator
{
    public static LocatedOutputs Find(string downloadsPath, string jobToken)
    {
        if (string.IsNullOrWhiteSpace(downloadsPath) || !Directory.Exists(downloadsPath))
        {
            return new LocatedOutputs(null, null, Array.Empty<string>());
        }

        var tokenPattern = $"_{jobToken}.";
        string? newestMedia = null;
        var newestMediaTime = DateTime.MinValue;
        string? newestThumbnail = null;
        var newestThumbnailTime = DateTime.MinValue;
        var subtitleFiles = new List<string>();

        foreach (var file in Directory.EnumerateFiles(downloadsPath))
        {
            if (!Path.GetFileName(file).Contains(tokenPattern, StringComparison.Ordinal) || MediaFileTypes.IsPartial(file))
                continue;

            if (MediaFileTypes.IsSubtitle(file))
            {
                subtitleFiles.Add(file);
            }
            else if (MediaFileTypes.IsImage(file))
            {
                // Strictly newer wins, so a tie keeps the first file enumerated,
                // matching the previous stable descending sort.
                var time = new FileInfo(file).LastWriteTimeUtc;
                if (newestThumbnail is null || time > newestThumbnailTime)
                {
                    newestThumbnail = file;
                    newestThumbnailTime = time;
                }
            }
            else
            {
                var time = new FileInfo(file).LastWriteTimeUtc;
                if (newestMedia is null || time > newestMediaTime)
                {
                    newestMedia = file;
                    newestMediaTime = time;
                }
            }
        }

        subtitleFiles = subtitleFiles
            .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)
            .ToList();

        return new LocatedOutputs(newestMedia, newestThumbnail, subtitleFiles);
    }
}
