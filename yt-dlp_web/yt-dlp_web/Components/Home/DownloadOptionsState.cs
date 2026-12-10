using System.Text.Json.Serialization;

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

    /// <summary>Clip is on when either bound has text (a blank end means "to the end").</summary>
    [JsonIgnore]
    public bool IsClipping => !string.IsNullOrWhiteSpace(ClipStart) || !string.IsNullOrWhiteSpace(ClipEnd);

    /// <summary>The panel shows Embed subtitles unchecked while clipping; the choice itself is kept.</summary>
    [JsonIgnore]
    public bool EmbedSubsChecked => EmbedSubs && !IsClipping;

    /// <summary>Clips can't embed subtitles, so the request asks for none whenever a clip is applied.</summary>
    public bool RequestsEmbedSubs(bool clipAllowed) => EmbedSubs && !(clipAllowed && IsClipping);
}

public sealed record DownloadResultSubtitle(string Url, string File);
