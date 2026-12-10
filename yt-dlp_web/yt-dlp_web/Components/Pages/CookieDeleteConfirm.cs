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
    /// toggle in the same <c>ytDownloadOptions</c> storage Cookies reads.
    /// A saved value wins, and when nothing is saved yet Home's startup default
    /// is on (<c>useCookies = cookieStatus is not null</c>); either way the
    /// toggle is on only while this browser actually has stored cookies,
    /// otherwise Download stays disabled with no explanation on screen.
    /// </summary>
    public static bool HomeUseCookiesOn(bool? savedUseCookies, bool hasStoredCookies) =>
        hasStoredCookies && (savedUseCookies ?? true);

    /// <summary>
    /// The "Use cookies" value Home writes on the next options save. Only a
    /// user flip (or the sign-in path turning it on) marks the toggle touched;
    /// until then the previously loaded saved value is written back (null when
    /// never saved), so unrelated option saves never freeze the derived
    /// default or erase a saved choice.
    /// </summary>
    public static bool? UseCookiesToSave(bool touched, bool currentValue, bool? loadedSavedValue) =>
        touched ? currentValue : loadedSavedValue;
}
