using Microsoft.AspNetCore.Http;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class ClientInfoServiceTests
{
    [Fact]
    public void GetClientIp_UsesFirstForwardedAddress()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Forwarded-For"] = " 203.0.113.5, 10.0.0.1";
        Assert.Equal("203.0.113.5", Create(context).GetClientIp());
    }

    [Fact]
    public void GetClientIp_FallsBackThroughProxyHeadersToConnection()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Real-IP"] = "198.51.100.8";
        context.Request.Headers["CF-Connecting-IP"] = "192.0.2.9";
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.10");
        Assert.Equal("198.51.100.8", Create(context).GetClientIp());

        context.Request.Headers.Remove("X-Real-IP");
        Assert.Equal("192.0.2.9", Create(context).GetClientIp());

        context.Request.Headers.Remove("CF-Connecting-IP");
        Assert.Equal("203.0.113.10", Create(context).GetClientIp());
    }

    [Fact]
    public void GetClientIp_ReturnsUnknownWithoutContextOrAddress()
    {
        Assert.Equal("Unknown", Create(null).GetClientIp());
        Assert.Equal("Unknown", Create(new DefaultHttpContext()).GetClientIp());
    }

    private static ClientInfoService Create(HttpContext? context)
    {
        var accessor = new HttpContextAccessor { HttpContext = context };
        return new ClientInfoService(accessor);
    }
}
