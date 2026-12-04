using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace yt_dlp_web.Services;

public sealed class BrowserCookieSession
{
    public string? BrowserId { get; internal set; }
    internal Uri? ActivityUri { get; set; }
}

public sealed class BrowserCookieActivityHandler(BrowserCookieSession session, IJSRuntime js) : CircuitHandler
{
    private long _lastRenewal = -60_000;

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next) => context =>
    {
        var work = next(context);
        if (session.ActivityUri is { } uri)
            _ = RenewIfDueAsync(uri);
        return work;
    };

    private async Task RenewIfDueAsync(Uri uri)
    {
        var previous = Interlocked.Read(ref _lastRenewal);
        var now = Environment.TickCount64;
        if (now - previous < 60_000 ||
            Interlocked.CompareExchange(ref _lastRenewal, now, previous) != previous)
            return;

        try
        {
            // Do not await the browser in the inbound handler. Its reply uses the same circuit.
            await js.InvokeVoidAsync("fetch", TimeSpan.FromSeconds(5), uri.AbsoluteUri,
                new { method = "POST", mode = "same-origin", credentials = "same-origin", redirect = "error" });
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException or InvalidOperationException)
        {
            // Keep the throttle when the browser is disconnected or the request fails.
        }
    }
}

public sealed class BrowserCookieMiddleware(RequestDelegate next, IOptions<YtDlpOptions> options)
{
    internal const string CookieName = "__Host-ytdlp_browser";
    internal const string LegacyCookieName = "ytdlp_browser";
    internal const string ActivityPath = "/_browser/activity";
    private const long RenewalIntervalMs = 60_000;
    private const int MaxRecentRenewals = 4096;
    private readonly Dictionary<string, long> _renewedAt = new(StringComparer.Ordinal);
    private long _nextPrune;

    public Task InvokeAsync(HttpContext context, BrowserCookieSession session, ICookieStore store)
    {
        bool activity = context.Request.Path == ActivityPath;
        bool pageLoad = HttpMethods.IsGet(context.Request.Method) &&
            context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>() != null;
        if (!activity && !pageLoad)
            return next(context);

        context.Response.Headers.CacheControl = "no-store";
        if (context.Request.Cookies.ContainsKey(LegacyCookieName))
            context.Response.Cookies.Delete(LegacyCookieName, new CookieOptions { Path = "/" });

        bool secure = IsSecureContext(context.Request);
        var id = context.Request.Cookies[CookieName];
        bool issue = id is not { Length: 64 } || !id.All(Uri.IsHexDigit);
        if (activity)
        {
            if (!secure || !HttpMethods.IsPost(context.Request.Method) ||
                !IsSameOrigin(context.Request) || issue)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            if (ShouldRenew(id!))
            {
                store.Touch(id!);
                Renew(context, id!);
            }
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        }

        if (!secure)
            return next(context);

        if (issue)
            id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        session.BrowserId = id;
        store.Touch(id!);
        Renew(context, id!);

        return next(context);
    }

    internal static bool IsSecureContext(HttpRequest request) =>
        request.IsHttps ||
        request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        request.Host.Host is "127.0.0.1" or "[::1]";

    private static bool IsSameOrigin(HttpRequest request)
    {
        if (request.Headers.TryGetValue("Sec-Fetch-Site", out var site) && site != "same-origin")
            return false;

        return Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var origin) &&
            request.Headers.Origin.Count == 1 &&
            string.Equals(request.Headers.Origin[0], origin.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
    }

    private bool ShouldRenew(string id)
    {
        lock (_renewedAt)
        {
            var now = Environment.TickCount64;
            if (_renewedAt.TryGetValue(id, out var previous) && now - previous < RenewalIntervalMs)
                return false;

            if (now >= _nextPrune)
            {
                foreach (var elapsed in _renewedAt.Where(entry => now - entry.Value >= RenewalIntervalMs).Select(entry => entry.Key).ToArray())
                    _renewedAt.Remove(elapsed);
                _nextPrune = now + RenewalIntervalMs;
            }

            if (_renewedAt.Count >= MaxRecentRenewals && !_renewedAt.ContainsKey(id))
                return false;

            _renewedAt[id] = now;
            return true;
        }
    }

    private void Renew(HttpContext context, string id) =>
        context.Response.Cookies.Append(CookieName, id, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = true,
            Path = "/",
            MaxAge = TimeSpan.FromHours(Math.Max(1, options.Value.CookieIdleHours))
        });
}
