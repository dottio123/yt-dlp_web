namespace yt_dlp_web.Services;

// Where focus lands after a delete confirmation (see DeleteFocusTarget).
public enum HistoryFocusTarget
{
    Error,
    Status,
    Search,
}

// Staged error-focus progression (see AdvanceErrorFocus): an error reported
// alongside a successful removal is focused only after the confirm dialog
// has closed, never in the render that closes it.
public enum HistoryErrorFocusStage
{
    None,
    Pending,
    AfterClose,
}

public static class HistoryPresentation
{
    public const string CheckingDetails = "Checking details\u2026";

    public const string NoMatchesMessage = "No downloads match your filters";

    // Text for the always-mounted live region: announces only the zero-match
    // result, so per-keystroke filtering does not chatter when matches exist.
    public static string FilterStatusMessage(int matchCount) =>
        matchCount == 0 ? NoMatchesMessage : string.Empty;

    // Live-region text after an action: a just-completed delete wins over the
    // filter result; with no downloads at all there is nothing to announce.
    public static string StatusRegionMessage(string? actionStatus, int matchCount, bool hasDownloads)
    {
        if (!string.IsNullOrEmpty(actionStatus))
            return actionStatus;
        return hasDownloads ? FilterStatusMessage(matchCount) : string.Empty;
    }

    public const string DownloadAllFilesAsZip = "Download all files as zip";

    private static string Counted(int count, string singular, string plural) =>
        $"{count} {(count == 1 ? singular : plural)}";

    // Confirm-dialog wording: counts and the item title only, never the
    // tokened server file names.
    public static (string Title, string Message) DeleteGroupConfirm(DownloadGroup group) =>
        ("Delete download?",
         $"Delete \"{group.Title}\" and its {Counted(group.Files.Count, "file", "files")}? This can't be undone.");

    public static (string Title, string Message) DeleteFileConfirm(
        string groupTitle, string fileName, IReadOnlyList<string> groupFileNames) =>
        ("Delete file?",
         $"Delete the {FileLabel(fileName, groupFileNames)} file from \"{groupTitle}\"? This can't be undone.");

    public static (string Title, string Message) DeleteSelectedConfirm(int downloadCount, int fileCount) =>
        ("Delete selected downloads?",
         $"Delete {Counted(downloadCount, "download", "downloads")} ({Counted(fileCount, "file", "files")})? This can't be undone.");

    public static (string Title, string Message) DeleteAllConfirm(int downloadCount, int fileCount) =>
        ("Delete all downloads?",
         downloadCount == 1
            ? $"Delete the download ({Counted(fileCount, "file", "files")})? This can't be undone."
            : $"Delete all {Counted(downloadCount, "download", "downloads")} ({Counted(fileCount, "file", "files")})? This can't be undone.");

    // Short status shown (and announced) after a delete completes.
    public static string DeletedGroupMessage(string groupTitle) => $"Deleted \"{groupTitle}\".";

    public static string DeletedFileMessage(string groupTitle, string fileName, IReadOnlyList<string> groupFileNames) =>
        $"Deleted the {FileLabel(fileName, groupFileNames)} file from \"{groupTitle}\".";

    public static string DeletedSelectedMessage(int downloadCount, int fileCount) =>
        $"Deleted {Counted(downloadCount, "download", "downloads")} ({Counted(fileCount, "file", "files")}).";

    public static string DeletedAllMessage(int downloadCount, int fileCount) =>
        downloadCount == 1
            ? $"Deleted the download ({Counted(fileCount, "file", "files")})."
            : $"Deleted all {Counted(downloadCount, "download", "downloads")} ({Counted(fileCount, "file", "files")}).";

    // Hint shown next to the toolbar zip button when the selection exceeds
    // the POST /download-zip token cap (button disabled in that case, so a
    // 400 never replaces the page); empty within the cap.
    public static string ZipLimitHint(int zipTokenCount) =>
        zipTokenCount > DownloadZipHelper.MaxTokenCount
            ? $"Select at most {DownloadZipHelper.MaxTokenCount} downloads to zip"
            : string.Empty;

    // Tokens of the selected groups that can be zipped (untokened groups are
    // single loose files and have no token for /download-zip).
    public static IReadOnlyList<string> ZipTokensFor(IReadOnlyList<DownloadGroup> selectedGroups) =>
        selectedGroups
            .Where(g => g.Token is not null)
            .Select(g => g.Token!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    // Selection identity for a group: its job token, or the main file name
    // for untokened (single loose file) groups.
    public static string GroupKey(DownloadGroup group) => group.Token ?? group.MainFile.Name;

    // The selected groups among the currently visible (filtered) groups, in
    // visible order. Selected keys for groups hidden by the current filter
    // stay in the caller's selection set; they are simply not counted here.
    public static IReadOnlyList<DownloadGroup> SelectedVisibleGroups(
        IReadOnlyList<DownloadGroup> visibleGroups, IReadOnlyCollection<string> selectedKeys) =>
        visibleGroups
            .Where(g => selectedKeys.Contains(GroupKey(g)))
            .ToList();

    // Outcome of a confirmed delete. A success status is reported only when
    // every targeted file was removed, with a refresh failure reported
    // alongside it (both messages). When a named delete failed, only the
    // delete failure is shown (the failed file names) and any refresh error
    // is dropped, exactly as before this change.
    public static (string? Status, string? Error) DeleteOutcome(
        string successMessage, string? failureError, string? refreshError) =>
        failureError is not null
            ? (null, failureError)
            : (successMessage, refreshError);

    // Advances the staged error focus by one render pass. The pass that
    // closes the confirm dialog only promotes Pending -> AfterClose (the
    // dialog is still closing/restoring opener focus then, and focusing an
    // element outside the open modal can fail); the following pass, with the
    // dialog fully closed, reports FocusError so the error callout is focused
    // last and keeps final focus.
    public static (HistoryErrorFocusStage Next, bool FocusError) AdvanceErrorFocus(HistoryErrorFocusStage stage) =>
        stage switch
        {
            HistoryErrorFocusStage.Pending => (HistoryErrorFocusStage.AfterClose, false),
            HistoryErrorFocusStage.AfterClose => (HistoryErrorFocusStage.None, true),
            _ => (HistoryErrorFocusStage.None, false),
        };

    // Where focus lands after a confirmed delete. When a successful removal
    // is reported together with a refresh error, the error wins focus;
    // otherwise the previous behaviour stands (status, else search box).
    public static HistoryFocusTarget DeleteFocusTarget(string? actionError, string? actionStatus)
    {
        if (!string.IsNullOrEmpty(actionError) && !string.IsNullOrEmpty(actionStatus))
            return HistoryFocusTarget.Error;
        return !string.IsNullOrEmpty(actionStatus) ? HistoryFocusTarget.Status : HistoryFocusTarget.Search;
    }

    public static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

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

    // Clean display title for a server file: the part before the job token (the same
    // title History groups show), or the bare file name when untokened. Never empty:
    // a name that is only a token falls back to the clean type/container label.
    public static string CleanTitle(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return string.Empty;

        var name = Path.GetFileName(fileName);
        var group = DownloadGroups.Group([new DownloadFileInfo(name, 0, DateTime.MinValue, $"download/{name}")])[0];
        return string.IsNullOrWhiteSpace(group.Title) ? FileLabel(name) : group.Title;
    }

    // Group-aware badges: when another file in the same group would get the
    // identical base label (e.g. "<token>.mp4" next to "<token>.f137.mp4"),
    // keep a token-free format discriminator (f137) on the file that has one
    // so the badges/labels stay distinguishable.
    public static IReadOnlyList<string> FileBadges(string fileName, IReadOnlyList<string> groupFileNames)
    {
        var badges = FileBadges(fileName);
        var label = string.Join(" \u00b7 ", badges);

        var collides = groupFileNames.Any(other =>
            !string.Equals(other, fileName, StringComparison.Ordinal)
            && string.Equals(FileLabel(other), label, StringComparison.OrdinalIgnoreCase));
        if (!collides)
            return badges;

        var discriminator = FormatDiscriminator(fileName);
        if (discriminator is null)
            return badges;

        var result = badges.ToList();
        result.Add(discriminator);
        return result;
    }

    public static string FileLabel(string fileName, IReadOnlyList<string> groupFileNames) =>
        string.Join(" \u00b7 ", FileBadges(fileName, groupFileNames));

    // One expanded-file row: the file, its group-aware badges computed once,
    // and the label derived from those same badges (used for the tooltip and
    // the play/download/delete accessible names).
    public sealed record HistoryFileRow(DownloadFileInfo File, IReadOnlyList<string> Badges, string Label);

    // Rows for every file in a group, in group order. Base badges and labels
    // for the whole sibling set are computed once here, instead of rebuilding
    // the sibling name list (and re-deriving badges) for every row; the
    // collision/discriminator rule matches FileBadges(fileName, groupFileNames).
    public static IReadOnlyList<HistoryFileRow> FileRows(DownloadGroup group)
    {
        var files = group.Files;
        var baseBadges = files.Select(f => FileBadges(f.Name)).ToList();
        var baseLabels = baseBadges.Select(b => string.Join(" \u00b7 ", b)).ToList();

        var rows = new List<HistoryFileRow>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            var badges = baseBadges[i];
            var label = baseLabels[i];

            var collides = false;
            for (var j = 0; j < files.Count && !collides; j++)
            {
                collides = !string.Equals(files[j].Name, files[i].Name, StringComparison.Ordinal)
                    && string.Equals(baseLabels[j], label, StringComparison.OrdinalIgnoreCase);
            }
            if (collides && FormatDiscriminator(files[i].Name) is { } discriminator)
            {
                badges = badges.Append(discriminator).ToList();
                label = string.Join(" \u00b7 ", badges);
            }

            rows.Add(new HistoryFileRow(files[i], badges, label));
        }

        return rows;
    }

    // Token-free segment before the extension, when it is a yt-dlp format id
    // (f137, bv137, ba140, ...) or a bare numeric itag; otherwise null.
    public static string? FormatDiscriminator(string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var lastDot = stem.LastIndexOf('.');
        if (lastDot < 0 || lastDot == stem.Length - 1)
            return null;

        var candidate = stem[(lastDot + 1)..];
        return IsFormatId(candidate) ? candidate : null;
    }

    private static bool IsFormatId(string candidate)
    {
        if (candidate.Length == 0)
            return false;
        if (candidate.All(char.IsDigit))
            return true;

        var i = 0;
        if (candidate[0] is 'f' or 'F')
        {
            i = 1;
        }
        else if (candidate[0] is 'b' or 'B')
        {
            i = 1;
            if (i < candidate.Length && candidate[i] is 'v' or 'V' or 'a' or 'A')
                i++;
            if (i == 2 && candidate.Length > 2 && candidate[1] is 'v' or 'V' && candidate[2] is 'a' or 'A')
                i = 3;
        }
        else
        {
            return false;
        }

        return i < candidate.Length && candidate[i..].All(char.IsDigit);
    }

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
