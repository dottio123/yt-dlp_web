using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public sealed class DownloadQueueRefreshTests
{
    [Fact]
    public async Task DisposeStopsLaterTicks()
    {
        var ticks = 0;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var loop = new DownloadQueueRefresh(() =>
        {
            Interlocked.Increment(ref ticks);
            started.TrySetResult();
            return Task.CompletedTask;
        }, TimeSpan.FromMilliseconds(10));

        loop.Start();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await loop.DisposeAsync();

        var stoppedAt = Volatile.Read(ref ticks);
        await Task.Delay(80);
        Assert.Equal(stoppedAt, Volatile.Read(ref ticks));
    }

    [Fact]
    public async Task DisposeJoinsAnInFlightTick()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var loop = new DownloadQueueRefresh(() =>
        {
            entered.Set();
            release.Wait(TimeSpan.FromSeconds(5));
            return Task.CompletedTask;
        }, TimeSpan.FromMilliseconds(5));

        loop.Start();
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
        var dispose = loop.DisposeAsync();
        await Task.Delay(50);
        Assert.False(dispose.IsCompleted);

        release.Set();
        await dispose;
    }

    [Fact]
    public async Task StartIsIdempotent()
    {
        var loop = new DownloadQueueRefresh(() => Task.CompletedTask, TimeSpan.FromMilliseconds(10));
        loop.Start();
        loop.Start();
        Assert.True(loop.IsRunning);
        await loop.DisposeAsync();
    }
}
