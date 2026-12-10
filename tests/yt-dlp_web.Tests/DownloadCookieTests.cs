using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadCookieTests : IDisposable
{
    private const string Video = "https://www.youtube.com/watch?v=abcdefghijk";
    private const string ErrorPrefix = "ERROR: [youtube] abcdefghijk: ";
    private const string BotCheck = "Sign in to confirm you're not a bot";
    private const string LoginHint = "Use --cookies-from-browser or --cookies for the authentication";
    private const string PleaseSignInError = "ERROR: [youtube] VjEddZh-z0g: Please sign in. This helps protect our community. " +
        LoginHint + ". See  https://github.com/yt-dlp/yt-dlp/wiki/FAQ#how-do-i-pass-cookies-to-yt-dlp " +
        "for how to manually pass cookies";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    [Fact]
    public void RecognizesBotCheckWithCurlyApostrophe() =>
        Assert.True(DownloadService.IsSignInDiagnostic(ErrorPrefix + "Sign in to confirm you’re not a bot."));

    [UnixProcessFact]
    public async Task UnsupportedWebmThumbnailKeepsMediaAndDeletesUnrequestedImage()
    {
        var error = DownloadService.UnsupportedThumbnailEmbeddingError;
        var (downloads, _, log) = Setup(error, "thumbnail-error");

        var result = await downloads.DownloadAsync(new() { Url = Video, EmbedThumbnail = true });

        Assert.True(result.Success);
        Assert.Equal("Thumbnail could not be embedded in this file type; file kept.", result.Warning);
        Assert.EndsWith(".webm", result.File);
        Assert.Null(result.ThumbnailFile);
        Assert.DoesNotContain(Directory.GetFiles(Root("downloads")), path => path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
        var warning = Assert.Single(log.GetDownloadLogs(), entry => entry.Type == "Warning");
        Assert.Equal("Download", warning.RelatedType);
    }

    [UnixProcessFact]
    public async Task UnsupportedThumbnailKeepsConvertedImageWhenSeparateThumbnailRequested()
    {
        var (downloads, _, _) = Setup(DownloadService.UnsupportedThumbnailEmbeddingError, "thumbnail-error-include");

        var result = await downloads.DownloadAsync(new() { Url = Video, EmbedThumbnail = true, IncludeThumbnail = true });

        Assert.True(result.Success);
        Assert.EndsWith(".jpg", result.ThumbnailFile);
        Assert.True(File.Exists(Root("downloads", result.ThumbnailFile!)));
    }

    [UnixProcessFact]
    public async Task UnsupportedAacThumbnailKeepsExistingMediaAsWarning()
    {
        var (downloads, _, _) = Setup(DownloadService.UnsupportedThumbnailEmbeddingError, "thumbnail-error-aac");

        var result = await downloads.DownloadAsync(new() { Url = Video, ExtractAudio = true, AudioFormat = "aac", EmbedThumbnail = true });

        Assert.True(result.Success);
        Assert.EndsWith(".aac", result.File);
        Assert.Equal("Thumbnail could not be embedded in this file type; file kept.", result.Warning);
    }

    [UnixProcessFact]
    public async Task UnsupportedWebmThumbnailWithoutMediaKeepsFailurePath()
    {
        var (downloads, _, _) = Setup(DownloadService.UnsupportedThumbnailEmbeddingError, "thumbnail-error-missing");

        var result = await downloads.DownloadAsync(new() { Url = Video, EmbedThumbnail = true });

        Assert.False(result.Success);
        Assert.Null(result.Warning);
    }

    [UnixProcessTheory]
    [InlineData(ErrorPrefix + BotCheck + ". Use --cookies-from-browser or --cookies.", true)]
    [InlineData(PleaseSignInError, true)]
    [InlineData(ErrorPrefix + "Please sign in.", true)]
    [InlineData(ErrorPrefix + "Authentication is required. " + LoginHint + ".", true)]
    [InlineData("[download] Destination: Please sign in.mp4", false)]
    [InlineData(ErrorPrefix + "Unable to download title: Please sign in", false)]
    [InlineData(ErrorPrefix + "Sign in to confirm your age", true)]
    [InlineData(ErrorPrefix + "Join this channel to get access to members-only content.", true)]
    [InlineData(ErrorPrefix + "This video is available to this channel's members on level: Supporter.", true)]
    [InlineData(ErrorPrefix + "Unsupported format: " + BotCheck, false)]
    [InlineData(ErrorPrefix + "Use --cookies for authentication", false)]
    [InlineData("ERROR: [generic] abcdefghijk: " + BotCheck, false)]
    [InlineData("[download] Destination: " + ErrorPrefix + BotCheck, false)]
    [InlineData("WARNING: [youtube] abcdefghijk: " + BotCheck, false)]
    [InlineData("ERROR: [youtube] invalid: " + BotCheck, false)]
    public async Task ReportsSignInErrorsWithoutRetryingWhenCookiesAreMissing(string error, bool signIn)
    {
        var (downloads, _, _) = Setup(error, "success");
        var result = await downloads.DownloadAsync(new() { Url = Video }, browserId: "empty-browser");
        Assert.False(result.Success);
        Assert.Equal(signIn, result.IsSignInError);
        Assert.False(result.SavedCookiesRejected);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
    }

    [UnixProcessTheory]
    [InlineData("success")]
    [InlineData("failure")]
    [InlineData("cancel")]
    [InlineData("inherited-pipes")]
    public async Task OptInUsesCookiesOnTheFirstAttemptAndAlwaysDeletesPrivateFile(string mode)
    {
        var (downloads, cookies, log) = Setup(ErrorPrefix + BotCheck, mode);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var progress = new ConcurrentQueue<DownloadProgressUpdate>();
        var download = downloads.DownloadAsync(new() { Url = Video }, progress.Enqueue,
            cts.Token, browserId: "browser");
        if (mode == "cancel")
        {
            while (!File.Exists(Root("ready")) && !download.IsCompleted)
                await Task.Delay(10, cts.Token);
            Assert.True(File.Exists(Root("ready")));
            cts.Cancel();
        }

        var result = await download.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(mode is "success" or "inherited-pipes", result.Success);
        Assert.Equal(mode == "failure", result.IsSignInError);
        Assert.Equal(mode == "failure", result.SavedCookiesRejected);
        if (mode == "cancel")
            Assert.Equal("Download cancelled", result.ErrorMessage);

        var call = Assert.Single(Invocations()).Split('|');
        Assert.Equal("cookies", call[0]);
        Assert.False(File.Exists(call[1] + ".part"));
        Assert.False(File.Exists(call[2]));
        Assert.False(Directory.Exists(Path.GetDirectoryName(call[2])));
        Assert.Contains(progress, update => update.StatusMessage == "Using your cookies");
        if (mode != "cancel")
        {
            var numeric = Assert.Single(progress, update => update.Percent == 25);
            Assert.Null(numeric.Speed);
            Assert.Null(numeric.Eta);
            Assert.Null(numeric.TotalSize);
        }
        var entries = log.GetDownloadLogs();
        Assert.DoesNotContain(entries, entry => entry.Message.Contains("synthetic-secret"));
        Assert.DoesNotContain("synthetic-secret", result.ErrorMessage ?? "");

        using var refreshed = Assert.IsType<CookieCheckout>(await cookies.CheckoutAsync("browser"));
        Assert.Contains("new-cookie-value", File.ReadAllText(refreshed.Path));
    }

    [UnixProcessFact]
    public async Task AcquisitionMarkerFollowsLimiterAndWaitingCancellationHasNone()
    {
        var limiter = SinglePermit();
        var (downloads, _, _) = Setup("", "queue", limiter: limiter);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await limiter.WaitAsync(timeout.Token);
        var cancelledProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        var remainingProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        using var waitingCts = new CancellationTokenSource();
        var cancelled = downloads.DownloadAsync(new() { Url = Video }, cancelledProgress.Enqueue, waitingCts.Token);
        var remaining = downloads.DownloadAsync(new() { Url = Video }, remainingProgress.Enqueue, timeout.Token);
        try
        {
            Assert.DoesNotContain(cancelledProgress, update => update.IsAcquired);
            Assert.DoesNotContain(remainingProgress, update => update.IsAcquired);
            waitingCts.Cancel();
            Assert.Equal("Download cancelled", (await cancelled.WaitAsync(timeout.Token)).ErrorMessage);
            Assert.DoesNotContain(cancelledProgress, update => update.IsAcquired);
            Assert.False(File.Exists(Root("trace")));
            Assert.True(limiter.IsSaturated);
        }
        finally
        {
            limiter.Release();
        }

        Assert.True((await remaining.WaitAsync(timeout.Token)).Success);
        Assert.Single(Invocations());
        Assert.Single(remainingProgress, update => update.IsAcquired);
        Assert.False(limiter.IsSaturated);
    }

    [UnixProcessFact]
    public async Task BlockedSameBrowserCheckoutDoesNotConsumePermitWhileCookieFreeRuns()
    {
        var limiter = TwoPermits();
        var (downloads, cookies, _) = Setup("", "checkout-block", limiter: limiter);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var first = downloads.DownloadAsync(new() { Url = Video + "&hold=1" },
            cancellationToken: timeout.Token, browserId: "browser");
        while (!File.Exists(Root("ready")) && !first.IsCompleted)
            await Task.Delay(10, timeout.Token);
        Assert.True(File.Exists(Root("ready")));
        Assert.StartsWith("cookies|", Assert.Single(Invocations()));

        var blockedProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        var blocked = downloads.DownloadAsync(new() { Url = Video }, blockedProgress.Enqueue,
            timeout.Token, browserId: "browser");
        await Task.Delay(200, timeout.Token);
        Assert.False(blocked.IsCompleted);
        Assert.DoesNotContain(blockedProgress, update => update.IsAcquired);
        Assert.Single(Invocations());

        var free = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: timeout.Token);
        Assert.True((await free.WaitAsync(timeout.Token)).Success);
        Assert.False(blocked.IsCompleted);
        Assert.DoesNotContain(blockedProgress, update => update.IsAcquired);
        Assert.Equal(2, Invocations().Length);
        Assert.StartsWith("anonymous|", Invocations()[1]);

        File.WriteAllText(Root("release"), "");
        Assert.True((await first.WaitAsync(timeout.Token)).Success);
        Assert.True((await blocked.WaitAsync(timeout.Token)).Success);
        Assert.Single(blockedProgress, update => update.IsAcquired);
        Assert.Equal(3, Invocations().Length);
        Assert.StartsWith("cookies|", Invocations()[2]);
        Assert.False(limiter.IsSaturated);
        Assert.Empty(limiter.ActiveTokens);
    }

    [UnixProcessFact]
    public async Task CancellingCheckoutWaitReleasesCheckoutWithoutConsumingPermit()
    {
        var limiter = TwoPermits();
        var (downloads, cookies, _) = Setup("", "checkout-block", limiter: limiter);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var first = downloads.DownloadAsync(new() { Url = Video + "&hold=1" },
            cancellationToken: timeout.Token, browserId: "browser");
        while (!File.Exists(Root("ready")) && !first.IsCompleted)
            await Task.Delay(10, timeout.Token);
        Assert.True(File.Exists(Root("ready")));

        using var waitingCts = new CancellationTokenSource();
        var waitingProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        var waiting = downloads.DownloadAsync(new() { Url = Video }, waitingProgress.Enqueue,
            waitingCts.Token, browserId: "browser");
        Assert.False(waiting.IsCompleted);
        waitingCts.Cancel();
        Assert.Equal("Download cancelled", (await waiting.WaitAsync(timeout.Token)).ErrorMessage);
        Assert.DoesNotContain(waitingProgress, update => update.IsAcquired);
        Assert.Single(Invocations());

        File.WriteAllText(Root("release"), "");
        Assert.True((await first.WaitAsync(timeout.Token)).Success);
        var next = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: timeout.Token, browserId: "browser");
        Assert.True((await next.WaitAsync(timeout.Token)).Success);
        Assert.Empty(limiter.ActiveTokens);

        // Both permits are reusable, so the cancelled wait neither leaked nor
        // over-released a permit.
        await limiter.WaitAsync(timeout.Token);
        await limiter.WaitAsync(timeout.Token);
        Assert.True(limiter.IsSaturated);
        limiter.Release();
        limiter.Release();
        Assert.False(limiter.IsSaturated);
    }

    [UnixProcessFact]
    public async Task DeletingCookiesWhileWaitingForPermitCancelsWithoutStartingProcess()
    {
        var limiter = SinglePermit();
        var (downloads, cookies, _) = Setup("", "checkout-block", limiter: limiter);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await limiter.WaitAsync(timeout.Token);
        try
        {
            var waitingProgress = new ConcurrentQueue<DownloadProgressUpdate>();
            var waiting = downloads.DownloadAsync(new() { Url = Video }, waitingProgress.Enqueue,
                timeout.Token, browserId: "browser");
            Assert.False(waiting.IsCompleted);
            Assert.DoesNotContain(waitingProgress, update => update.IsAcquired);
            Assert.False(File.Exists(Root("trace")));

            var deletion = cookies.DeleteAsync("browser");
            Assert.Equal("Download cancelled because your cookies were deleted.",
                (await waiting.WaitAsync(timeout.Token)).ErrorMessage);
            Assert.True(await deletion.WaitAsync(timeout.Token));
            Assert.DoesNotContain(waitingProgress, update => update.IsAcquired);
            Assert.False(File.Exists(Root("trace")));
        }
        finally
        {
            limiter.Release();
        }

        var next = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: timeout.Token);
        Assert.True((await next.WaitAsync(timeout.Token)).Success);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
        Assert.Empty(limiter.ActiveTokens);
        await limiter.WaitAsync(timeout.Token);
        Assert.True(limiter.IsSaturated);
        limiter.Release();
        Assert.False(limiter.IsSaturated);
    }

    [UnixProcessTheory]
    [InlineData(false, "Download cancelled")]
    [InlineData(true, "Download timed out after 180 minutes")]
    public async Task CancellingPermitWaitWithCookiesHeldPreservesAttribution(bool timingOut, string message)
    {
        var limiter = SinglePermit();
        var timeoutClock = timingOut ? new ManualTimeoutClock() : null;
        var (downloads, cookies, _) = Setup("", "checkout-block", limiter: limiter, clock: timeoutClock);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var caller = new CancellationTokenSource();
        await limiter.WaitAsync(timeout.Token);
        try
        {
            var waitingProgress = new ConcurrentQueue<DownloadProgressUpdate>();
            var waiting = downloads.DownloadAsync(new() { Url = Video }, waitingProgress.Enqueue,
                caller.Token, browserId: "browser");
            Assert.False(waiting.IsCompleted);
            Assert.DoesNotContain(waitingProgress, update => update.IsAcquired);
            Assert.False(File.Exists(Root("trace")));

            if (timingOut)
                timeoutClock!.ExpireFirst();
            else
                caller.Cancel();
            var result = await waiting.WaitAsync(timeout.Token);
            Assert.Equal(message, result.ErrorMessage);
            Assert.Equal(timingOut, result.TimedOut);
            Assert.DoesNotContain(waitingProgress, update => update.IsAcquired);
            Assert.False(File.Exists(Root("trace")));
        }
        finally
        {
            limiter.Release();
        }

        var next = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: timeout.Token, browserId: "browser");
        Assert.True((await next.WaitAsync(timeout.Token)).Success);
        Assert.StartsWith("cookies|", Assert.Single(Invocations()));
        Assert.Empty(limiter.ActiveTokens);
        await limiter.WaitAsync(timeout.Token);
        Assert.True(limiter.IsSaturated);
        limiter.Release();
        Assert.False(limiter.IsSaturated);
    }

    [UnixProcessTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunnerCancelsWaiterAndProcessTreeAndReusesPermit(bool expireFirst)
    {
        var limiter = SinglePermit();
        var timeoutClock = new ManualTimeoutClock();
        var killing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var releaseKill = new ManualResetEventSlim();
        var (downloads, _, _) = Setup("", "queue", limiter: limiter, clock: timeoutClock,
            terminate: expireFirst ? process =>
            {
                killing.SetResult();
                Assert.True(releaseKill.Wait(TimeSpan.FromSeconds(10)));
                process.Kill(entireProcessTree: true);
            } : null);
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddScoped<IDownloadService>(_ => downloads)
            .BuildServiceProvider();
        var clock = new DownloadJobRunnerTests.ObservingClock();
        using var runner = DownloadJobRunnerTests.Runner(provider, clock);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await runner.StartAsync(deadline.Token);
        var owner = DownloadJobOwner.ForBrowser("browser");
        var running = Assert.Single(runner.Submit(owner,
            [new(new() { Url = Video + "&hold=1" })], null, deadline.Token).Jobs);
        try
        {
            await clock.WaitForRow(runner, owner, running.Id, row => row.Progress?.Percent == 25);
            var waiting = Assert.Single(runner.Submit(owner, [new(new() { Url = Video })], null, deadline.Token).Jobs);
            await clock.WaitForRow(runner, owner, waiting.Id,
                row => row.Progress?.StatusMessage == "Waiting for another download to finish...");
            Assert.Equal(DownloadJobState.Queued, Assert.Single(runner.List(owner), row => row.Id == waiting.Id).State);
            var output = Assert.Single(Invocations()).Split('|')[1];
            Assert.True(File.Exists(output + ".part"));
            using var parent = Process.GetProcessById(int.Parse(File.ReadAllText(Root("pid"))));
            using var child = Process.GetProcessById(int.Parse(File.ReadAllText(Root("descendant"))));

            Assert.True(runner.Cancel(owner, waiting.Id));
            Assert.Equal(DownloadJobState.Cancelled, (await clock.WaitTerminal(runner, owner, waiting.Id)).State);
            Assert.Single(Invocations());
            Assert.True(limiter.IsSaturated);
            if (expireFirst)
            {
                timeoutClock.ExpireFirst();
                await killing.Task.WaitAsync(deadline.Token);
            }
            Assert.True(runner.Cancel(owner, running.Id));
            releaseKill.Set();
            var finished = await clock.WaitTerminal(runner, owner, running.Id);
            Assert.Equal(expireFirst ? DownloadJobState.Failed : DownloadJobState.Cancelled, finished.State);
            Assert.Equal(expireFirst ? "Download timed out after 180 minutes" : "Download cancelled", finished.Diagnostic);
            await Task.WhenAll(parent.WaitForExitAsync(deadline.Token), child.WaitForExitAsync(deadline.Token));
            Assert.False(File.Exists(output + ".part"));
            Assert.Empty(limiter.ActiveTokens);

            var next = Assert.Single(runner.Submit(owner, [new(new() { Url = Video })], null, deadline.Token).Jobs);
            Assert.Equal(DownloadJobState.Done, (await clock.WaitTerminal(runner, owner, next.Id)).State);
            Assert.Equal(2, Invocations().Length);
            Assert.False(limiter.IsSaturated);
        }
        finally
        {
            releaseKill.Set();
            await runner.StopAsync(deadline.Token);
        }
    }

    private sealed class ManualTimeoutClock : TimeProvider
    {
        private Action? _expireFirst;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Interlocked.CompareExchange(ref _expireFirst, () => callback(state), null);
            return base.CreateTimer(callback, state, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        public void ExpireFirst() => _expireFirst!();
    }

    private static DownloadLimiter SinglePermit() => new(Options.Create(new YtDlpOptions { MaxConcurrentDownloads = 1 }));

    private static DownloadLimiter TwoPermits() => new(Options.Create(new YtDlpOptions { MaxConcurrentDownloads = 2 }));

    [UnixProcessFact]
    public async Task UnlimitedLimiterAcquiresEveryRequestWithoutWaiting()
    {
        var (downloads, _, _) = Setup("", "hold", maxConcurrentDownloads: 0);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var firstProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        var secondProgress = new ConcurrentQueue<DownloadProgressUpdate>();
        var first = downloads.DownloadAsync(new() { Url = Video }, firstProgress.Enqueue, timeout.Token);
        var second = downloads.DownloadAsync(new() { Url = Video }, secondProgress.Enqueue, timeout.Token);
        while (!File.Exists(Root("trace")) || Invocations().Length < 2) await Task.Delay(10, timeout.Token);
        Assert.Contains(firstProgress, update => update.IsAcquired);
        Assert.Contains(secondProgress, update => update.IsAcquired);
        File.WriteAllText(Root("release"), "");
        Assert.All(await Task.WhenAll(first, second), result => Assert.True(result.Success));
    }

    [UnixProcessFact]
    public async Task DeletingCookiesStopsTheRunningProcessBeforeReturning()
    {
        var (downloads, cookies, _) = Setup(ErrorPrefix + BotCheck, "cancel");
        await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var download = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: cts.Token, browserId: "browser");
        while (!File.Exists(Root("ready")) && !download.IsCompleted)
            await Task.Delay(10, cts.Token);
        Assert.True(File.Exists(Root("ready")));
        var tempPath = Assert.Single(Invocations()).Split('|')[2];
        var pid = int.Parse(File.ReadAllText(Root("pid")).Trim());
        Assert.True(await cookies.DeleteAsync("browser").WaitAsync(cts.Token));
        Assert.False(File.Exists(tempPath));
        Assert.Null(await cookies.CheckoutAsync("browser"));
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(pid));
        Assert.Equal("Download cancelled because your cookies were deleted.", (await download).ErrorMessage);
    }

    [UnixProcessFact]
    public async Task FailedKillBoundsCancellationAndDeletionButQuarantinesJarUntilExit()
    {
        var (downloads, cookies, _) = Setup(ErrorPrefix + BotCheck, "cancel",
            _ => throw new System.ComponentModel.Win32Exception("Synthetic kill failure"));
        await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var download = downloads.DownloadAsync(new() { Url = Video }, cancellationToken: cts.Token, browserId: "browser");
        while (!File.Exists(Root("ready")) && !download.IsCompleted)
            await Task.Delay(10, cts.Token);
        Assert.True(File.Exists(Root("ready")));
        var jar = Assert.Single(Invocations()).Split('|')[2];
        using var child = Process.GetProcessById(int.Parse(File.ReadAllText(Root("pid")).Trim()));
        try
        {
            var deletion = cookies.DeleteAsync("browser");
            Assert.Equal("Download cancelled because your cookies were deleted.",
                (await download.WaitAsync(TimeSpan.FromSeconds(3))).ErrorMessage);
            Assert.False(await deletion.WaitAsync(TimeSpan.FromSeconds(6)));
            Assert.True(File.Exists(jar));
            Assert.Null(await cookies.CheckoutAsync("browser"));

            child.Kill();
            Assert.True(await cookies.DeleteAsync("browser").WaitAsync(cts.Token));
            Assert.False(File.Exists(jar));
        }
        finally
        {
            if (!child.HasExited)
                child.Kill();
        }
    }

    [UnixProcessFact]
    public async Task CompleteLookingErrorOnStdoutIsNotASignInError()
    {
        var (downloads, cookies, _) = Setup(ErrorPrefix + BotCheck, "stdout");
        await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed);
        var result = await downloads.DownloadAsync(new() { Url = Video });
        Assert.False(result.IsSignInError);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
    }

    [UnixProcessTheory]
    [InlineData("https://youtube.com.example.net/", "browser")]
    [InlineData(Video, null)]
    public async Task CookiesAreUnusedWithoutAnOptedInYouTubeDownload(string url, string? browserId)
    {
        var (downloads, cookies, _) = Setup(PleaseSignInError, "success");
        await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed);
        var result = await downloads.DownloadAsync(new() { Url = url }, browserId: browserId);
        Assert.False(result.Success);
        Assert.False(result.SavedCookiesRejected);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
    }

    [UnixProcessFact]
    public async Task ApiIgnoresBrowserCookiesAndBodyIdWhilePageIssuesProtectedIdentity()
    {
        var (_, _, _) = Setup(ErrorPrefix + BotCheck, "success");
        using var app = StartApp();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var client = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = await ListenAddress(app, timeout.Token) };
            client.DefaultRequestHeaders.Host = "server.example";
            client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
            using var page = await client.GetAsync("/", timeout.Token);
            page.EnsureSuccessStatusCode();
            var issued = Assert.Single(page.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-ytdlp_browser="));
            var browserCookie = issued.Split(';')[0];
            var browserId = browserCookie["__Host-ytdlp_browser=".Length..];
            Assert.Matches("^[A-F0-9]{64}$", browserId);
            Assert.Contains("httponly", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=lax", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("; secure", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("max-age=86400", issued, StringComparison.OrdinalIgnoreCase);
            Assert.True(page.Headers.CacheControl?.NoStore);
            var html = await page.Content.ReadAsStringAsync(timeout.Token);
            Assert.DoesNotContain(browserId, html);
            Assert.Contains("<!--Blazor:", html);

            using var legacyActivity = new HttpRequestMessage(HttpMethod.Post, "/_browser/activity");
            legacyActivity.Headers.Add("Sec-Fetch-Site", "same-origin");
            legacyActivity.Headers.Add("Origin", "https://server.example");
            legacyActivity.Headers.Add("Cookie", "ytdlp_browser=" + new string('A', 64));
            using var legacyRejected = await client.SendAsync(legacyActivity, timeout.Token);
            Assert.Equal(HttpStatusCode.Forbidden, legacyRejected.StatusCode);
            var legacyExpired = Assert.Single(legacyRejected.Headers.GetValues("Set-Cookie"));
            Assert.StartsWith("ytdlp_browser=;", legacyExpired);
            Assert.Contains("expires=", legacyExpired);

            var protection = DataProtectionProvider.Create(new DirectoryInfo(Root("config", "keys")),
                builder => builder.SetApplicationName("ytdlp_web"));
            var cookies = new CookieStore(Root("config", "cookies"), protection, Options.Create(new YtDlpOptions()), TimeProvider.System);
            Assert.Null((await CookieStoreTests.Upload(cookies, browserId, CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
            client.DefaultRequestHeaders.Add("Cookie", browserCookie);
            var storedFile = Assert.Single(Directory.GetFiles(Root("config", "cookies"), "*.bin"));
            var oldActivity = DateTime.UtcNow.AddHours(-1);
            File.SetLastWriteTimeUtc(storedFile, oldActivity);
            using var revisit = await client.GetAsync("/", timeout.Token);
            revisit.EnsureSuccessStatusCode();
            Assert.Contains(revisit.Headers.GetValues("Set-Cookie"), value => value.StartsWith(browserCookie + ";"));
            Assert.True(File.GetLastWriteTimeUtc(storedFile) > oldActivity);
            File.SetLastWriteTimeUtc(storedFile, oldActivity);
            using var crossOrigin = new HttpRequestMessage(HttpMethod.Post, "/_browser/activity");
            crossOrigin.Headers.Add("Sec-Fetch-Site", "same-site");
            using var rejected = await client.SendAsync(crossOrigin, timeout.Token);
            Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);
            Assert.False(rejected.Headers.Contains("Set-Cookie"));
            Assert.True(File.GetLastWriteTimeUtc(storedFile) <= oldActivity);

            using var activity = new HttpRequestMessage(HttpMethod.Post, "/_browser/activity");
            activity.Headers.Add("Sec-Fetch-Site", "same-origin");
            activity.Headers.Add("Origin", "https://server.example");
            activity.Headers.Add("Cookie", browserCookie + "; ytdlp_browser=" + new string('A', 64));
            using var renewed = await client.SendAsync(activity, timeout.Token);
            Assert.Equal(HttpStatusCode.NoContent, renewed.StatusCode);
            Assert.Contains(renewed.Headers.GetValues("Set-Cookie"), value =>
                value.StartsWith(browserCookie + ";") && value.Contains("max-age=86400") && value.Contains("; secure"));
            Assert.Contains(renewed.Headers.GetValues("Set-Cookie"), value =>
                value.StartsWith("ytdlp_browser=;") && value.Contains("expires="));
            Assert.True(File.GetLastWriteTimeUtc(storedFile) > oldActivity);

            client.DefaultRequestHeaders.Remove("X-Forwarded-Proto");
            client.DefaultRequestHeaders.Host = null;
            File.SetLastWriteTimeUtc(storedFile, oldActivity);
            using var localhostActivity = new HttpRequestMessage(HttpMethod.Post, "/_browser/activity");
            localhostActivity.Headers.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
            using var localhostRenewed = await client.SendAsync(localhostActivity, timeout.Token);
            Assert.Equal(HttpStatusCode.NoContent, localhostRenewed.StatusCode);
            Assert.False(localhostRenewed.Headers.Contains("Set-Cookie"));
            Assert.True(File.GetLastWriteTimeUtc(storedFile) <= oldActivity);

            File.SetLastWriteTimeUtc(storedFile, oldActivity);
            using var lanActivity = new HttpRequestMessage(HttpMethod.Post, "/_browser/activity");
            lanActivity.Headers.Host = "server.lan";
            lanActivity.Headers.Add("Origin", "http://server.lan");
            using var lanRenewed = await client.SendAsync(lanActivity, timeout.Token);
            Assert.Equal(HttpStatusCode.Forbidden, lanRenewed.StatusCode);
            Assert.False(lanRenewed.Headers.Contains("Set-Cookie"));

            using var lanPage = new HttpRequestMessage(HttpMethod.Get, "/cookies");
            lanPage.Headers.Host = "server.lan";
            using var lanCookies = await client.SendAsync(lanPage, timeout.Token);
            Assert.Equal(HttpStatusCode.OK, lanCookies.StatusCode);
            Assert.Contains("Cookie upload needs HTTPS.", await lanCookies.Content.ReadAsStringAsync(timeout.Token));
            Assert.False(lanCookies.Headers.TryGetValues("Set-Cookie", out var lanSetCookies) &&
                lanSetCookies.Any(value => value.StartsWith("__Host-ytdlp_browser=")));
            Assert.True(File.GetLastWriteTimeUtc(storedFile) <= oldActivity);
            using var response = await client.PostAsJsonAsync("/api/download", new { url = Video, browserId }, timeout.Token);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
        }
        finally
        {
            if (!app.HasExited)
            {
                app.Kill(entireProcessTree: true);
                await app.WaitForExitAsync();
            }
        }
    }

    private (DownloadService Downloads, CookieStore Cookies, LoggingService Log) Setup(string error, string mode,
        Action<Process>? terminate = null, int maxConcurrentDownloads = 4, DownloadLimiter? limiter = null, TimeProvider? clock = null)
    {
        File.WriteAllText(Root("error"), error);
        File.WriteAllText(Root("mode"), mode);
        var executable = Root("fake-yt-dlp");
        File.WriteAllText(executable, """
            #!/bin/sh
            set -eu
            root="$(dirname "$0")"
            cookies=""
            ignore_config=""
            while [ "$#" -gt 0 ]; do
              case "$1" in
                --ignore-config) ignore_config="yes" ;;
                --cookies) cookies="$2"; shift ;;
                -o) template="$2"; shift ;;
                --) break ;;
              esac
              shift
            done
            test "$ignore_config" = "yes"
            out="$(printf '%s' "$template" | sed 's/%(title).150B/fixture/g; s/%(ext)s/mp4/g')"
            case "$(cat "$root/mode")" in
              thumbnail-error-aac) out="${out%.mp4}.aac" ;;
              thumbnail-error*) out="${out%.mp4}.webm" ;;
            esac
            if [ "$(cat "$root/mode")" = "queue" ]; then
              printf 'anonymous|%s\n' "$out" >> "$root/trace"
              case "$2" in
                *hold=1*)
                  mkfifo "$root/gate"
                  (read -r line < "$root/gate") &
                  echo "$!" > "$root/descendant"
                  echo "$$" > "$root/pid"
                  touch "$out.part"
                  printf '%s\n' 'download-progress:25%|10MiB|N/A|1MiB/s|00:05|Fixture Title'
                  wait
                  ;;
                *) touch "$out" ;;
              esac
              exit 0
            fi
            if [ "$(cat "$root/mode")" = "hold" ]; then
              printf 'anonymous|%s\n' "$out" >> "$root/trace"
              touch "$out.part" "$root/ready"
              while [ ! -f "$root/release" ]; do sleep 0.01; done
              touch "$out"
              exit 0
            fi
            if [ "$(cat "$root/mode")" = "checkout-block" ]; then
              if [ -z "$cookies" ]; then
                printf 'anonymous|%s\n' "$out" >> "$root/trace"
              else
                printf 'cookies|%s|%s\n' "$out" "$cookies" >> "$root/trace"
                sed 's/synthetic-secret/new-cookie-value/' "$cookies" > "$cookies.new"
                cat "$cookies.new" > "$cookies"
                rm "$cookies.new"
              fi
              case "$2" in
                *hold=1*) touch "$out.part" "$root/ready"; while [ ! -f "$root/release" ]; do sleep 0.01; done; touch "$out" ;;
                *) touch "$out" ;;
              esac
              exit 0
            fi
            if [ -z "$cookies" ]; then
              printf 'anonymous|%s\n' "$out" >> "$root/trace"
              case "$(cat "$root/mode")" in
                thumbnail-error|thumbnail-error-include|thumbnail-error-aac) touch "$out" "${out%.*}.jpg"; cat "$root/error" >&2; exit 1 ;;
                thumbnail-error-missing) touch "$out.part"; cat "$root/error" >&2; exit 1 ;;
              esac
              touch "$out.part"
              if [ "$(cat "$root/mode")" = "stdout" ]; then
                cat "$root/error"
              else
                cat "$root/error" >&2
              fi
              exit 1
            fi
            printf 'cookies|%s|%s\n' "$out" "$cookies" >> "$root/trace"
            sed 's/synthetic-secret/new-cookie-value/' "$cookies" > "$cookies.new"
            cat "$cookies.new" > "$cookies"
            rm "$cookies.new"
            printf '%s\n' 'download-progress:25%|10MiB synthetic-secret|N/A|1MiB/s synthetic-secret|00:05 synthetic-secret|Fixture Title'
            case "$(cat "$root/mode")" in
              success) touch "$out" ;;
              hold) touch "$out.part" "$root/ready"; while [ ! -f "$root/release" ]; do sleep 0.01; done; touch "$out" ;;
              failure) touch "$out.part"; printf "%s\n" "ERROR: [youtube] abcdefghijk: Sign in to confirm you're not a bot. synthetic-secret" >&2; exit 1 ;;
              cancel) echo "$$" > "$root/pid"; touch "$out.part" "$root/ready"; exec sleep 30 ;;
              inherited-pipes) touch "$out"; sleep 10 & echo "$!" > "$root/descendant" ;;
            esac
            """.ReplaceLineEndings("\n") + "\n");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var options = Options.Create(new YtDlpOptions { ExecutablePath = executable, MaxConcurrentDownloads = maxConcurrentDownloads });
        var cookieStore = new CookieStore(Root("cookies"), new EphemeralDataProtectionProvider(), options, TimeProvider.System);
        var log = new LoggingService(Root("logs"));
        return (new DownloadService(log, new DownloadStore(Root("downloads")), options, limiter ?? new DownloadLimiter(options), cookieStore, clock)
            { TerminateProcessOverride = terminate },
            cookieStore, log);
    }

    private Process StartApp()
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var arg in new[]
        {
            typeof(DownloadService).Assembly.Location,
            "--contentRoot", _root.FullName,
            "--Kestrel:Endpoints:Http:Url=http://127.0.0.1:0",
            $"--YtDlp:ExecutablePath={Root("fake-yt-dlp")}"
        })
            start.ArgumentList.Add(arg);
        return Process.Start(start)!;
    }

    private static async Task<Uri> ListenAddress(Process app, CancellationToken cancellationToken)
    {
        const string marker = "Now listening on: ";
        while (await app.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
        {
            int index = line.IndexOf(marker, StringComparison.Ordinal);
            if (index >= 0)
                return new Uri(line[(index + marker.Length)..]);
        }
        throw new InvalidOperationException("Test server exited before reporting its listening address.");
    }

    private string Root(params string[] parts) => Path.Combine([_root.FullName, .. parts]);
    private string[] Invocations() => File.ReadAllLines(Root("trace"));
    public void Dispose()
    {
        if (File.Exists(Root("descendant")))
        {
            try
            {
                using var child = Process.GetProcessById(int.Parse(File.ReadAllText(Root("descendant")).Trim()));
                child.Kill();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
            }
        }
        _root.Delete(recursive: true);
    }
}

public sealed class UnixProcessFactAttribute : FactAttribute
{
    public UnixProcessFactAttribute()
    {
        if (OperatingSystem.IsWindows())
            Skip = "Uses a POSIX fake yt-dlp process. Run with the repository's Docker test command.";
    }
}

public sealed class UnixProcessTheoryAttribute : TheoryAttribute
{
    public UnixProcessTheoryAttribute()
    {
        if (OperatingSystem.IsWindows())
            Skip = "Uses a POSIX fake yt-dlp process. Run with the repository's Docker test command.";
    }
}
