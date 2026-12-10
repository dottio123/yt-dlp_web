namespace yt_dlp_web.Components.Home;

/// <summary>
/// The Download button's post-submit confirmation (Q15 addendum): after a successful
/// submit the button swaps its label for about two seconds, then returns to normal.
/// Pure label/timing logic so Home only owns the timer and the disabled state.
/// </summary>
public static class DownloadSubmitFeedback
{
    /// <summary>How long the confirmation stays on the button.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    /// <summary>"Added ✓" for one job, "Added N ✓" for a batch.</summary>
    public static string Label(int submittedCount) =>
        submittedCount <= 1 ? "Added ✓" : $"Added {submittedCount} ✓";
}
