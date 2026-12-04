using System.Text.Json;
using Microsoft.JSInterop;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class BrowserCookieActivityTests
{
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
