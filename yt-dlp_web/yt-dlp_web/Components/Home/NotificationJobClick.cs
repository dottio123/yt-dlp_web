using yt_dlp_web.Services;

namespace yt_dlp_web.Components.Home;

/// <summary>Where a download-notification click lands (DRH-255).</summary>
public enum NotificationJobClickAction
{
    /// <summary>Nothing sensible to open; do nothing.</summary>
    None,

    /// <summary>Open the finished job's result card.</summary>
    OpenResult,

    /// <summary>Show the failed job's error card (from its final snapshot).</summary>
    ShowFailure,

    /// <summary>Scroll to the Downloads list (the row is still listed, or the list is the context).</summary>
    ScrollToJobs,

    /// <summary>A pruned success: its file is in History.</summary>
    GoToHistory
}

/// <summary>
/// Decides a notification click from the live row, falling back to the final
/// snapshot remembered before the row was pruned/cleared. A still-listed
/// cancelled (or still-running) job scrolls to the list that shows it instead
/// of doing nothing; a pruned failure re-shows its error from the snapshot.
/// </summary>
public static class NotificationJobClick
{
    public static (NotificationJobClickAction Action, DownloadJobSnapshot? Job) Resolve(
        DownloadJobSnapshot? liveJob, DownloadJobSnapshot? rememberedJob) =>
        liveJob is not null
            ? liveJob.State switch
            {
                DownloadJobState.Done => (NotificationJobClickAction.OpenResult, liveJob),
                DownloadJobState.Failed => (NotificationJobClickAction.ShowFailure, liveJob),
                _ => (NotificationJobClickAction.ScrollToJobs, liveJob)
            }
            : rememberedJob switch
            {
                { State: DownloadJobState.Done } => (NotificationJobClickAction.GoToHistory, rememberedJob),
                { State: DownloadJobState.Failed } => (NotificationJobClickAction.ShowFailure, rememberedJob),
                { } => (NotificationJobClickAction.ScrollToJobs, rememberedJob),
                null => (NotificationJobClickAction.None, null)
            };
}
