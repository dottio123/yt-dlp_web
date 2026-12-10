namespace yt_dlp_web.Components.Home;

/// <summary>
/// Binds the cookie-retry prompt to the failure currently displayed. A retry
/// armed for one job must not be picked up by a generic cookie upload (shown
/// when no cookies are saved yet) while a different failure — e.g. a restored
/// pruned error — is on screen.
/// </summary>
public static class CookieRetryBinding
{
    /// <summary>True when the armed retry id belongs to the displayed failure.</summary>
    public static bool AppliesToDisplayedFailure(string? armedJobId, string? displayedErrorJobId) =>
        armedJobId is not null && armedJobId == displayedErrorJobId;

    /// <summary>
    /// Retry id to capture when a cookie upload starts: the armed id only when
    /// the retry prompt applies to the displayed failure, otherwise null (the
    /// upload saves cookies and retries nothing).
    /// </summary>
    public static string? JobIdToBindAtUploadStart(string? armedJobId, string? displayedErrorJobId) =>
        AppliesToDisplayedFailure(armedJobId, displayedErrorJobId) ? armedJobId : null;
}
