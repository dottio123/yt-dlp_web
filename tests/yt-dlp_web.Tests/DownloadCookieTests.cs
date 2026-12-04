using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class DownloadCookieTests : IDisposable
{
    private const string Video = "https://www.youtube.com/watch?v=fixture";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    [UnixProcessTheory]
    [InlineData("Sign in to confirm you're not a bot", true)]
    [InlineData("Please confirm your age", true)]
    [InlineData("Members-only content", true)]
    [InlineData("Use --cookies for authentication", true)]
    [InlineData("Network connection failed", false)]
    public async Task ReportsSignInErrorsWithoutRetryingWhenCookiesAreMissing(string error, bool signIn)
    {
        var (downloads, _, _) = Setup(error, "success");
        var result = await downloads.DownloadAsync(new() { Url = Video }, browserId: "empty-browser");
        Assert.False(result.Success);
        Assert.Equal(signIn, result.IsSignInError);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
    }

    [UnixProcessTheory]
    [InlineData("success")]
    [InlineData("failure")]
    [InlineData("cancel")]
    public async Task RetriesOnceWithFreshJobAndAlwaysDeletesPrivateFile(string mode)
    {
        var (downloads, cookies, log) = Setup("Sign in to confirm you're not a bot", mode);
        Assert.Null((await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed)).Error);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var progress = new ConcurrentQueue<string>();
        var download = downloads.DownloadAsync(new() { Url = Video }, update => progress.Enqueue(update.StatusMessage),
            cts.Token, browserId: "browser");
        if (mode == "cancel")
        {
            while (!File.Exists(Root("ready")) && !download.IsCompleted)
                await Task.Delay(10, cts.Token);
            Assert.True(File.Exists(Root("ready")));
            cts.Cancel();
        }

        var result = await download;
        Assert.Equal(mode == "success", result.Success);
        Assert.Equal(mode == "failure", result.IsSignInError);
        if (mode == "cancel")
            Assert.Equal("Download cancelled", result.ErrorMessage);

        var calls = Invocations();
        Assert.Equal(2, calls.Length);
        var first = calls[0].Split('|');
        var second = calls[1].Split('|');
        Assert.Equal("anonymous", first[0]);
        Assert.Equal("cookies", second[0]);
        Assert.NotEqual(first[1], second[1]);
        Assert.False(File.Exists(first[1] + ".part"));
        Assert.False(File.Exists(second[1] + ".part"));
        Assert.False(File.Exists(second[2]));
        Assert.False(Directory.Exists(Path.GetDirectoryName(second[2])));
        Assert.Contains("Retrying with your cookies", progress);
        var entries = log.GetDownloadLogs();
        Assert.Single(entries, entry => entry.Message == "Retrying with your cookies" && entry.RelatedType == "Download");
        Assert.DoesNotContain(entries, entry => entry.Message.Contains("synthetic-secret"));
        Assert.DoesNotContain("synthetic-secret", result.ErrorMessage ?? "");

        using var refreshed = Assert.IsType<CookieCheckout>(cookies.Checkout("browser"));
        Assert.Contains("new-cookie-value", File.ReadAllText(refreshed.Path));
    }

    [UnixProcessTheory]
    [InlineData("https://youtube.com.example.net/", "Sign in to confirm")]
    [InlineData(Video, "Network connection failed")]
    public async Task StoredCookiesAloneDoNotTriggerRetry(string url, string error)
    {
        var (downloads, cookies, _) = Setup(error, "success");
        await CookieStoreTests.Upload(cookies, "browser", CookieStoreTests.Header + CookieStoreTests.Allowed);
        var result = await downloads.DownloadAsync(new() { Url = url }, browserId: "browser");
        Assert.False(result.Success);
        Assert.StartsWith("anonymous|", Assert.Single(Invocations()));
    }

    [UnixProcessFact]
    public async Task ApiIgnoresBrowserCookiesAndBodyIdWhilePageIssuesProtectedIdentity()
    {
        var (_, _, _) = Setup("Sign in to confirm", "success");
        using var app = StartApp();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var client = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = await ListenAddress(app, timeout.Token) };
            client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
            using var page = await client.GetAsync("/", timeout.Token);
            page.EnsureSuccessStatusCode();
            var issued = Assert.Single(page.Headers.GetValues("Set-Cookie"), value => value.StartsWith("ytdlp_browser="));
            var browserCookie = issued.Split(';')[0];
            var browserId = browserCookie["ytdlp_browser=".Length..];
            Assert.Matches("^[A-F0-9]{64}$", browserId);
            Assert.Contains("httponly", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("; secure", issued, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("max-age=86400", issued, StringComparison.OrdinalIgnoreCase);
            Assert.True(page.Headers.CacheControl?.NoStore);
            var html = await page.Content.ReadAsStringAsync(timeout.Token);
            Assert.DoesNotContain(browserId, html);
            Assert.Contains("<!--Blazor:", html);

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

    private (DownloadService Downloads, CookieStore Cookies, LoggingService Log) Setup(string error, string mode)
    {
        File.WriteAllText(Root("error"), error);
        File.WriteAllText(Root("mode"), mode);
        var executable = Root("fake-yt-dlp");
        File.WriteAllText(executable, """
            #!/bin/sh
            set -eu
            root="$(dirname "$0")"
            cookies=""
            while [ "$#" -gt 0 ]; do
              case "$1" in
                --cookies) cookies="$2"; shift ;;
                -o) template="$2"; shift ;;
                --) break ;;
              esac
              shift
            done
            out="$(printf '%s' "$template" | sed 's/%(title).150B/fixture/g; s/%(ext)s/mp4/g')"
            if [ -z "$cookies" ]; then
              printf 'anonymous|%s\n' "$out" >> "$root/trace"
              touch "$out.part"
              cat "$root/error" >&2
              exit 1
            fi
            printf 'cookies|%s|%s\n' "$out" "$cookies" >> "$root/trace"
            sed 's/synthetic-secret/new-cookie-value/' "$cookies" > "$cookies.new"
            cat "$cookies.new" > "$cookies"
            rm "$cookies.new"
            case "$(cat "$root/mode")" in
              success) touch "$out" ;;
              failure) touch "$out.part"; printf 'Sign in to confirm synthetic-secret\n' >&2; exit 1 ;;
              cancel) touch "$out.part" "$root/ready"; exec sleep 30 ;;
            esac
            """.ReplaceLineEndings("\n") + "\n");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var options = Options.Create(new YtDlpOptions { ExecutablePath = executable });
        var cookieStore = new CookieStore(Root("cookies"), new EphemeralDataProtectionProvider(), options, TimeProvider.System);
        var log = new LoggingService(Root("logs"));
        return (new DownloadService(log, new DownloadStore(Root("downloads")), options, new DownloadLimiter(options), cookieStore),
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
    public void Dispose() => _root.Delete(recursive: true);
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
