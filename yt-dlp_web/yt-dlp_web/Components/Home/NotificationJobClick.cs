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
/// Decides a notification click from the live row, falling back to the compact
/// outcome remembered before the row was pruned/cleared
/// (<see cref="TerminalClickHistory"/>: state always, snapshot only for
/// failures). A still-listed cancelled (or still-running) job scrolls to the
/// list that shows it instead of doing nothing; a pruned failure re-shows its
/// error from the remembered snapshot.
/// </summary>
public static class NotificationJobClick
{
    public static (NotificationJobClickAction Action, DownloadJobSnapshot? Job) Resolve(
        DownloadJobSnapshot? liveJob, DownloadJobState? rememberedState,
        DownloadJobSnapshot? rememberedFailure) =>
        liveJob is not null
            ? liveJob.State switch
            {
                DownloadJobState.Done => (NotificationJobClickAction.OpenResult, liveJob),
                DownloadJobState.Failed => (NotificationJobClickAction.ShowFailure, liveJob),
                _ => (NotificationJobClickAction.ScrollToJobs, liveJob)
            }
            : rememberedState switch
            {
                DownloadJobState.Done => (NotificationJobClickAction.GoToHistory, rememberedFailure),
                DownloadJobState.Failed when rememberedFailure is not null =>
                    (NotificationJobClickAction.ShowFailure, rememberedFailure),
                DownloadJobState.Failed => (NotificationJobClickAction.None, null),
                { } => (NotificationJobClickAction.ScrollToJobs, rememberedFailure),
                null => (NotificationJobClickAction.None, null)
            };
}
