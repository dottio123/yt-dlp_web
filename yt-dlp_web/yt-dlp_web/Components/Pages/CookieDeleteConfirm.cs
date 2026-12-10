namespace yt_dlp_web.Components.Pages;

/// <summary>Outcome of a click on the cookie delete button.</summary>
public enum CookieDeleteClick
{
    /// <summary>First click (or first click after the window expired): arm the inline confirm, do not delete.</summary>
    Armed,

    /// <summary>Second click inside the window: delete now.</summary>
    Confirmed,
}

/// <summary>
/// Two-click delete guard for the Cookies page: the first click arms an inline
/// "Yes, delete" confirm, a second click within <see cref="ConfirmWindow"/>
/// confirms, and the arm expires on its own so a stray later click can never
/// delete. Time is caller-supplied so the state machine is unit-testable
/// without timers.
/// </summary>
public sealed class CookieDeleteConfirm
{
    /// <summary>How long the inline "Yes, delete" button stays armed.</summary>
    public static readonly TimeSpan ConfirmWindow = TimeSpan.FromSeconds(5);

    private DateTimeOffset _armedAt;

    public bool IsAwaitingConfirmation { get; private set; }

    /// <summary>Arm (or re-arm) the confirm starting at <paramref name="now"/>.</summary>
    public void RequestConfirmation(DateTimeOffset now)
    {
        IsAwaitingConfirmation = true;
        _armedAt = now;
    }

    public void Cancel() => IsAwaitingConfirmation = false;

    /// <summary>
    /// Register a click on the delete/confirm button. An expired arm counts as
    /// a fresh first click (re-arms) rather than a confirm, so a click landing
    /// after the window can never delete by surprise.
    /// </summary>
    public CookieDeleteClick Click(DateTimeOffset now)
    {
        if (!IsAwaitingConfirmation || IsExpired(now))
        {
            RequestConfirmation(now);
            return CookieDeleteClick.Armed;
        }

        Cancel();
        return CookieDeleteClick.Confirmed;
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
    /// Whether Home's "Use cookies" will be on for this browser. A saved value
    /// (when browser storage carries one) wins; otherwise fall back to Home's
    /// startup rule in <c>Home.razor</c> (<c>useCookies = cookieStatus is not null</c>),
    /// since Home does not persist the toggle today.
    /// </summary>
    public static bool HomeUseCookiesOn(bool? savedUseCookies, bool hasStoredCookies) =>
        savedUseCookies ?? hasStoredCookies;
}
