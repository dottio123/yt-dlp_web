namespace yt_dlp_web.Components.Pages;

/// <summary>
/// Two-click delete guard for the Cookies page with separate arm/confirm
/// actions: the original "Delete my cookies now" button only arms the inline
/// confirm (<see cref="RequestConfirmation"/>), and deletion is possible only
/// through an explicit, unexpired "Yes, delete" click (<see cref="TryConfirm"/>).
/// Repeated clicks on the original button re-arm but can never delete, and the
/// arm expires on its own. Time is caller-supplied so the state machine is
/// unit-testable without timers.
/// </summary>
public sealed class CookieDeleteConfirm
{
    /// <summary>How long the inline "Yes, delete" button stays armed.</summary>
    public static readonly TimeSpan ConfirmWindow = TimeSpan.FromSeconds(5);

    private DateTimeOffset _armedAt;

    public bool IsAwaitingConfirmation { get; private set; }

    /// <summary>
    /// Arm (or re-arm) the confirm starting at <paramref name="now"/>. Called
    /// only by the original delete button; never deletes by itself.
    /// </summary>
    public void RequestConfirmation(DateTimeOffset now)
    {
        IsAwaitingConfirmation = true;
        _armedAt = now;
    }

    public void Cancel() => IsAwaitingConfirmation = false;

    /// <summary>
    /// Confirm deletion. Called only by the explicit "Yes, delete" button.
    /// Returns true exactly once per arm, only within
    /// <see cref="ConfirmWindow"/>; an expired or missing arm disarms and
    /// returns false, so a click queued before the confirm rendered (or after
    /// it expired) can never delete.
    /// </summary>
    public bool TryConfirm(DateTimeOffset now)
    {
        if (!IsAwaitingConfirmation)
            return false;

        var unexpired = !IsExpired(now);
        Cancel();
        return unexpired;
    }

    /// <summary>Disarm if the window has elapsed. Returns true when state changed.</summary>
    public bool ExpireIfStale(DateTimeOffset now)
    {
        if (!IsAwaitingConfirmation || !IsExpired(now))
            return false;

        Cancel();
        return true;
    }

    private bool IsExpired(DateTimeOffset now) => now - _armedAt >= ConfirmWindow;

    /// <summary>
    /// Whether Home's "Use cookies" is on for this browser. Home persists the
    /// toggle in the same <c>ytDownloadOptions</c> storage Cookies reads, so a
    /// saved value wins; when nothing is saved yet, fall back to Home's
    /// startup default in <c>Home.razor</c> (<c>useCookies = cookieStatus is not null</c>).
    /// </summary>
    public static bool HomeUseCookiesOn(bool? savedUseCookies, bool hasStoredCookies) =>
        savedUseCookies ?? hasStoredCookies;
}
