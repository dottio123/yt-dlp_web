namespace yt_dlp_web.Services;

public sealed record DownloadGroup(
    string Title,
    string? Token,
    DateTime Date,
    long TotalSize,
    DownloadFileInfo MainFile,
    IReadOnlyList<DownloadFileInfo> Files);

public static class DownloadGroups
{
    // yt-dlp job token: yyyyMMdd_HHmmss_ + 8 hex chars, followed by a dot before the extension.
    // Token length: 8 + 1 + 6 + 1 + 8 = 24 chars.
    private const int TokenLength = 24;

    public static IReadOnlyList<DownloadGroup> Group(IReadOnlyList<DownloadFileInfo> files)
    {
        var parsed = files
            .Select(f => (File: f, Info: TryParseToken(f.Name)))
            .ToList();

        var tokened = parsed.Where(p => p.Info is not null).ToList();
        var untokened = parsed.Where(p => p.Info is null).Select(p => p.File).ToList();

        var groups = tokened
            .GroupBy(p => p.Info!.Token, StringComparer.Ordinal)
            .Select(g => BuildGroup(g.Key, g.Select(p => p.File).ToList(), g.First().Info!.Title, g.First().Info!.Date))
            .Concat(untokened.Select(f => new DownloadGroup(f.Name, null, f.Modified, f.Size, f, new[] { f })))
            .ToList();

        return groups;
    }

    private static DownloadGroup BuildGroup(string token, List<DownloadFileInfo> files, string title, DateTime date)
    {
        var totalSize = files.Sum(f => f.Size);
        var mainFile = files.FirstOrDefault(f => MediaFileTypes.IsVideo(f.Name) || MediaFileTypes.IsAudio(f.Name))
            ?? files.OrderByDescending(f => f.Modified).First();
        return new DownloadGroup(title, token, date, totalSize, mainFile, files);
    }

    private static TokenInfo? TryParseToken(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;

        // Find every dot; the token ends right before a dot. Try each dot position from the end.
        for (var dot = fileName.LastIndexOf('.'); dot >= TokenLength; dot = fileName.LastIndexOf('.', dot - 1))
        {
            var tokenStart = dot - TokenLength;
            var candidate = fileName.Substring(tokenStart, TokenLength);

            // Validate structure: yyyyMMdd_HHmmss_XXXXXXXX
            if (candidate[8] != '_' || candidate[15] != '_')
                continue;

            if (!candidate.Substring(0, 8).All(char.IsDigit))
                continue;
            if (!candidate.Substring(9, 6).All(char.IsDigit))
                continue;
            if (!candidate.Substring(16, 8).All(IsHex))
                continue;

            var token = candidate;
            var title = fileName[..tokenStart].TrimEnd('_');

            // Parse date manually from yyyyMMdd_HHmmss
            if (!int.TryParse(token.AsSpan(0, 4), out var year)
                || !int.TryParse(token.AsSpan(4, 2), out var month)
                || !int.TryParse(token.AsSpan(6, 2), out var day)
                || !int.TryParse(token.AsSpan(9, 2), out var hour)
                || !int.TryParse(token.AsSpan(11, 2), out var minute)
                || !int.TryParse(token.AsSpan(13, 2), out var second))
                continue;

            try
            {
                var date = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc).ToLocalTime();
                return new TokenInfo(token, title, date);
            }
            catch (ArgumentOutOfRangeException)
            {
                continue;
            }
        }

        return null;
    }

    private static bool IsHex(char c) =>
        (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

    private sealed record TokenInfo(string Token, string Title, DateTime Date);
}
