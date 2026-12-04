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
    private const string CookieName = "ytdlp_browser";
    internal const string ActivityPath = "/_browser/activity";

    public Task InvokeAsync(HttpContext context, BrowserCookieSession session, ICookieStore store)
    {
        var id = context.Request.Cookies[CookieName];
        bool issue = id is not { Length: 64 } || !id.All(Uri.IsHexDigit);
        if (context.Request.Path == ActivityPath)
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsPost(context.Request.Method) ||
                !IsSameOrigin(context.Request) || issue)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            store.Touch(id!);
            Renew(context, id!);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        }

        if (issue)
            id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        session.BrowserId = id;
        bool pageLoad = context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>() != null;
        if (pageLoad)
        {
            store.Touch(id!);
            context.Response.Headers.CacheControl = "no-store";
        }
        if (issue || pageLoad)
            Renew(context, id!);

        return next(context);
    }

    private static bool IsSameOrigin(HttpRequest request)
    {
        if (request.Headers.TryGetValue("Sec-Fetch-Site", out var site))
            return site == "same-origin";

        // Browsers can omit Fetch Metadata on plain HTTP, including private LAN deployments.
        return Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var origin) &&
            request.Headers.Origin.Count == 1 &&
            string.Equals(request.Headers.Origin[0], origin.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
    }

    private void Renew(HttpContext context, string id) =>
        context.Response.Cookies.Append(CookieName, id, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
            Path = "/",
            MaxAge = TimeSpan.FromHours(Math.Max(1, options.Value.CookieIdleHours))
        });
}
