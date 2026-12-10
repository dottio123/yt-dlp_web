namespace yt_dlp_web.Tests;

using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using yt_dlp_web.Components;

// The History delete-error focus is sequenced on ConfirmDialog.CloseAsync:
// the page awaits it (modal closed, opener focus restored by dialog.js)
// before pending the error focus, so the error keeps final focus. These
// tests pin that CloseAsync really awaits the close interop — it does not
// complete while the gated JS close is still in flight — and is idempotent.
public sealed class ConfirmDialogCloseTests
{
    [Fact]
    public async Task CloseAsync_AwaitsCloseInteropBeforeCompleting()
    {
        var js = new FakeJSRuntime { Gate = new TaskCompletionSource() };
        var dialog = OpenDialog(js);

        var closeTask = dialog.CloseAsync();

        Assert.False(closeTask.IsCompleted);
        Assert.Equal(new[] { "ytDialog.close" }, js.Calls);

        js.Gate.SetResult();
        await closeTask;

        Assert.True(closeTask.IsCompletedSuccessfully);

        // Idempotent: a second close (e.g. the render-driven path) does not
        // re-invoke the JS close, so it cannot restore opener focus again.
        await dialog.CloseAsync();
        Assert.Single(js.Calls);
    }

    [Fact]
    public async Task CloseAsync_WhenNotOpen_DoesNothing()
    {
        var js = new FakeJSRuntime();
        var dialog = new ConfirmDialog();
        Set(dialog, "JS", js);

        await dialog.CloseAsync();

        Assert.Empty(js.Calls);
    }

    private static ConfirmDialog OpenDialog(FakeJSRuntime js)
    {
        var dialog = new ConfirmDialog();
        Set(dialog, "JS", js);
        var wasOpen = typeof(ConfirmDialog).GetField("_wasOpen",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(wasOpen);
        wasOpen!.SetValue(dialog, true);
        return dialog;
    }

    private static void Set(ConfirmDialog dialog, string property, object value)
    {
        var info = typeof(ConfirmDialog).GetProperty(property,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.NotNull(info);
        info!.SetValue(dialog, value);
    }

    private sealed class FakeJSRuntime : IJSRuntime
    {
        public List<string> Calls { get; } = new();

        public TaskCompletionSource? Gate { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            Calls.Add(identifier);
            return new ValueTask<TValue>(WaitForGateAsync<TValue>());

            async Task<TValue> WaitForGateAsync<T>()
            {
                if (Gate is not null)
                    await Gate.Task;
                return default!;
            }
        }
    }
}
