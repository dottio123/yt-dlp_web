using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Microsoft.Net.Http.Headers;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class BrowserCookieActivityTests
{
    [Theory]
    [InlineData("https", "server.example:7022", true)]
    [InlineData("http", "LOCALHOST:7022", true)]
    [InlineData("http", "127.0.0.1:7022", true)]
    [InlineData("http", "[::1]:7022", true)]
    [InlineData("http", "192.168.1.20:7022", false)]
    [InlineData("http", "localhost.example:7022", false)]
    [InlineData("http", "127.0.0.2:7022", false)]
    public async Task IssuesOnlyHostPrefixedSecureIdAndExpiresLegacyId(string scheme, string host, bool secure)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        var oldId = new string('A', 64);
        context.Request.Headers.Cookie = "ytdlp_browser=" + oldId;
        var session = new BrowserCookieSession();
        var middleware = new BrowserCookieMiddleware(_ => Task.CompletedTask, Options.Create(new YtDlpOptions()));

        await middleware.InvokeAsync(context, session, null!);

        Assert.Equal(secure, BrowserCookieMiddleware.IsSecureContext(context.Request));
        var headers = context.Response.Headers.SetCookie.Select(value => SetCookieHeaderValue.Parse(value!)).ToArray();
        var expired = Assert.Single(headers, value => value.Name == "ytdlp_browser");
        Assert.Equal("/", expired.Path.Value);
        Assert.True(expired.Expires < DateTimeOffset.UtcNow);
        if (secure)
        {
            var current = Assert.Single(headers, value => value.Name == "__Host-ytdlp_browser");
            Assert.True(current.Secure);
            Assert.True(current.HttpOnly);
            Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Strict, current.SameSite);
            Assert.Equal("/", current.Path.Value);
            Assert.False(current.Domain.HasValue);
            Assert.Equal(TimeSpan.FromDays(1), current.MaxAge);
            Assert.Equal(session.BrowserId, current.Value.Value);
            Assert.NotEqual(oldId, session.BrowserId);
        }
        else
        {
            Assert.Single(headers);
            Assert.Null(session.BrowserId);
        }
    }

    [Fact]
    public async Task InboundActivityFetchesOnceWithoutWaitingForTheBrowser()
    {
        var session = new BrowserCookieSession();
        var js = new PendingJs();
        var handler = new BrowserCookieActivityHandler(session, js).CreateInboundActivityHandler(_ => Task.CompletedTask);
        await handler(null!);
        Assert.Equal(0, js.Calls);

        session.ActivityUri = new Uri("https://example.test/prefix/_browser/activity");
        await handler(null!).WaitAsync(TimeSpan.FromSeconds(1));
        await handler(null!).WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(1, js.Calls);
        Assert.Equal("fetch", js.Identifier);
        Assert.Equal(session.ActivityUri.AbsoluteUri, Assert.IsType<string>(js.Arguments![0]));
        using var request = JsonDocument.Parse(JsonSerializer.Serialize(js.Arguments[1]));
        Assert.Equal("POST", request.RootElement.GetProperty("method").GetString());
        Assert.Equal("same-origin", request.RootElement.GetProperty("credentials").GetString());
        js.Complete.SetResult();
    }

    private sealed class PendingJs : IJSRuntime
    {
        public int Calls { get; private set; }
        public string? Identifier { get; private set; }
        public object?[]? Arguments { get; private set; }
        public TaskCompletionSource Complete { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            Calls++;
            Identifier = identifier;
            Arguments = args;
            await Complete.Task.WaitAsync(cancellationToken);
            return default!;
        }
    }
}
