using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public sealed class BrowserCookieSession
{
    public string? BrowserId { get; internal set; }
}

public sealed class BrowserCookieMiddleware(RequestDelegate next, IOptions<YtDlpOptions> options)
{
    private const string CookieName = "ytdlp_browser";

    public Task InvokeAsync(HttpContext context, BrowserCookieSession session, ICookieStore store)
    {
        var id = context.Request.Cookies[CookieName];
        bool issue = id is not { Length: 64 } || !id.All(Uri.IsHexDigit);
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
        {
            context.Response.Cookies.Append(CookieName, id!, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = context.Request.IsHttps,
                Path = "/",
                MaxAge = TimeSpan.FromHours(Math.Max(1, options.Value.CookieIdleHours))
            });
        }

        return next(context);
    }
}
