using System.Text.Json.Serialization;
using yt_dlp_web.Services;

namespace yt_dlp_web.Components.Home;

public sealed class DownloadOptionsState
{
    public bool ExtractAudio { get; set; }
    public string AudioFormat { get; set; } = "mp3";
    public bool DownloadSubs { get; set; }
    public string SubLangs { get; set; } = "en";
    public bool IncludeThumbnail { get; set; }
    public string Quality { get; set; } = "best";
    public bool PreferMp4 { get; set; }
    public bool EmbedMetadata { get; set; }
    public bool EmbedChapters { get; set; }
    public bool EmbedThumbnail { get; set; }
    public bool EmbedSubs { get; set; }
    public string ClipStart { get; set; } = string.Empty;
    public string ClipEnd { get; set; } = string.Empty;
    public string SponsorBlockMode { get; set; } = "off";
    public List<string> SponsorBlockCategories { get; set; } =
        ["sponsor", "selfpromo", "interaction", "music_offtopic"];
    public bool ShowOptions { get; set; }
    public bool KeepRunning { get; set; }

    /// <summary>
    /// Saved "Use cookies" choice. Null means never saved (older storage), so
    /// Home keeps its default of on when this browser has stored cookies.
    /// </summary>
    public bool? UseCookies { get; set; }

    /// <summary>Clip is on when either bound has text (a blank end means "to the end").</summary>
    [JsonIgnore]
    public bool IsClipping => !string.IsNullOrWhiteSpace(ClipStart) || !string.IsNullOrWhiteSpace(ClipEnd);

    /// <summary>Clips keep subtitles as a separate trimmed file, so the option says so.</summary>
    [JsonIgnore]
    public string EmbedSubsLabel => IsClipping ? "Subtitles (separate .vtt file)" : "Subtitles";

    /// <summary>Shown under the Embed subtitles option only while clipping.</summary>
    [JsonIgnore]
    public string? EmbedSubsHint => IsClipping
        ? "Clips can't embed subtitles. They're saved as a separate .vtt file trimmed to the clip."
        : null;

    /// <summary>Audio-only files can't carry embedded chapters or subtitles.</summary>
    [JsonIgnore]
    public bool EmbedChaptersAndSubsDisabled => ExtractAudio;

    /// <summary>Values sent with a download; the raw choices stay saved for when Extract audio is off again.</summary>
    [JsonIgnore]
    public bool EffectiveEmbedChapters => EmbedChapters && !ExtractAudio;

    [JsonIgnore]
    public bool EffectiveEmbedSubs => EmbedSubs && !ExtractAudio;

    /// <summary>
    /// Applies a SponsorBlock category chip click. Clicking any chip while the mode is
    /// Off switches it to Remove, keeping the chip's new checked state.
    /// </summary>
    public void ToggleSponsorBlockCategory(string category, bool selected)
    {
        if (selected)
        {
            if (!SponsorBlockCategories.Contains(category))
                SponsorBlockCategories.Add(category);
        }
        else
        {
            SponsorBlockCategories.Remove(category);
        }

        if (SponsorBlockMode == "off")
            SponsorBlockMode = "remove";
    }

    /// <summary>
    /// Copies persisted values from a deserialized saved state into this instance,
    /// normalizing allow-listed fields so older or hand-edited payloads fall back to
    /// defaults instead of carrying invalid values. A null category list keeps this
    /// instance's current categories. Clip bounds are not persisted, and
    /// KeepRunning/UseCookies belong to Home's interactive state, so none of those
    /// are copied here; Home applies its touched-field precedence itself.
    /// </summary>
    public void CopyPersistedValuesFrom(DownloadOptionsState saved)
    {
        ExtractAudio = saved.ExtractAudio;
        AudioFormat = YtDlpArguments.AudioFormats.Contains(saved.AudioFormat) ? saved.AudioFormat : "mp3";
        DownloadSubs = saved.DownloadSubs;
        SubLangs = YtDlpArguments.SubtitleLanguages.Contains(saved.SubLangs) ? saved.SubLangs : "en";
        IncludeThumbnail = saved.IncludeThumbnail;
        Quality = saved.Quality is "best" or "2160" or "1440" or "1080" or "720" or "480" or "smallest"
            ? saved.Quality
            : "best";
        PreferMp4 = saved.PreferMp4;
        EmbedMetadata = saved.EmbedMetadata;
        EmbedChapters = saved.EmbedChapters;
        EmbedThumbnail = saved.EmbedThumbnail;
        EmbedSubs = saved.EmbedSubs;
        SponsorBlockMode = saved.SponsorBlockMode is "remove" or "mark" ? saved.SponsorBlockMode : "off";
        if (saved.SponsorBlockCategories is { } savedCategories)
        {
            SponsorBlockCategories = savedCategories
                .Where(YtDlpArguments.IsSponsorBlockCategory)
                .ToList();
        }
        ShowOptions = saved.ShowOptions;
    }

    /// <summary>
    /// Snapshot to persist. Quality, KeepRunning and UseCookies are resolved by Home
    /// (remembered-quality and touched-field precedence) and passed in; categories are
    /// normalized to the canonical allow-list order. Clip bounds are intentionally
    /// not saved, matching what <see cref="CopyPersistedValuesFrom"/> restores.
    /// </summary>
    public DownloadOptionsState ToPersistedState(string quality, bool keepRunning, bool? useCookies) => new()
    {
        ExtractAudio = ExtractAudio,
        AudioFormat = AudioFormat,
        DownloadSubs = DownloadSubs,
        SubLangs = SubLangs,
        IncludeThumbnail = IncludeThumbnail,
        Quality = quality,
        PreferMp4 = PreferMp4,
        EmbedMetadata = EmbedMetadata,
        EmbedChapters = EmbedChapters,
        EmbedThumbnail = EmbedThumbnail,
        EmbedSubs = EmbedSubs,
        SponsorBlockMode = SponsorBlockMode,
        SponsorBlockCategories = YtDlpArguments.SponsorBlockCategoryOptions
            .Where(category => SponsorBlockCategories?.Contains(category) == true)
            .ToList(),
        ShowOptions = ShowOptions,
        KeepRunning = keepRunning,
        UseCookies = useCookies
    };
}

/// <summary>Secondary preview text for direct media links that have no thumbnail.</summary>
public static class LinkPreviewText
{
    /// <summary>
    /// Returns "host · FILETYPE" only for a direct media link: the URL path (or, failing
    /// that, the title) must end in a playable media extension per <see cref="MediaFileTypes"/>.
    /// </summary>
    public static string? HostAndFileType(string? url, string? title = null)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
            return null;

        var extension = MediaFileTypes.IsPlayable(uri.AbsolutePath)
            ? Path.GetExtension(uri.AbsolutePath)
            : MediaFileTypes.IsPlayable(title ?? string.Empty)
                ? Path.GetExtension(title!)
                : null;
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        return $"{uri.Host} · {extension.TrimStart('.').ToUpperInvariant()}";
    }
}

public sealed record DownloadResultSubtitle(string Url, string File);
