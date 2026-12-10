using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class ApiEndpointsTests : IClassFixture<ApiEndpointsTests.WebFactory>
{
    private readonly HttpClient _client;
    private readonly string _downloads;

    public ApiEndpointsTests(WebFactory factory)
    {
        _client = factory.CreateClient();
        _downloads = factory.DownloadsDir;
    }

    [Fact]
    public async Task Healthz_ReturnsOk()
    {
        var response = await _client.GetAsync("/healthz");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("ok", body!["status"]);
    }

    [Fact]
    public async Task ApiDownloads_Get_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/downloads");
        response.EnsureSuccessStatusCode();
        var list = await response.Content.ReadFromJsonAsync<List<DownloadFileInfo>>();
        Assert.NotNull(list);
        Assert.Empty(list);
    }

    [Fact]
    public async Task ApiDownloads_DeleteAll_ReturnsOk()
    {
        var response = await _client.DeleteAsync("/api/downloads");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownloads_DeleteOne_ValidFile_ReturnsOk()
    {
        var file = Path.Combine(_downloads, "test.mp4");
        File.WriteAllText(file, "content");

        var response = await _client.DeleteAsync("/api/downloads/test.mp4");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(File.Exists(file));
    }

    [Fact]
    public async Task ApiDownloads_DeleteOne_Traversal_ReturnsRejected()
    {
        var response = await _client.DeleteAsync("/api/downloads/../secret.txt");
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Download_ExistingFile_ReturnsAttachment()
    {
        var file = Path.Combine(_downloads, "play.mp4");
        File.WriteAllText(file, "video-bytes");

        var response = await _client.GetAsync("/download/play.mp4");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("play.mp4", response.Content.Headers.ContentDisposition.FileName);
    }

    [Fact]
    public async Task Download_MissingFile_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/download/missing.mp4");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Download_Traversal_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/download/../config/keys/key.xml");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZip_InvalidToken_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/download-zip/not-a-token");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZip_ValidToken_ReturnsZip()
    {
        var token = "20261205_201616_5a3ebf16";
        File.WriteAllText(Path.Combine(_downloads, $"Show_{token}.mp4"), "video");
        File.WriteAllText(Path.Combine(_downloads, $"Show_{token}.en.vtt"), "sub");

        var response = await _client.GetAsync($"/download-zip/{token}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Show.zip", response.Content.Headers.ContentDisposition!.FileName);

        var entries = ZipEntryContents(await response.Content.ReadAsByteArrayAsync());
        Assert.Equal(2, entries.Count);
        Assert.Equal("video", entries[$"Show_{token}.mp4"]);
        Assert.Equal("sub", entries[$"Show_{token}.en.vtt"]);
    }

    private static List<string> ZipEntryNames(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        return zip.Entries.Select(e => e.FullName).ToList();
    }

    private static Dictionary<string, string> ZipEntryContents(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var contents = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in zip.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            contents[entry.FullName] = reader.ReadToEnd();
        }

        return contents;
    }

    [Fact]
    public async Task DownloadZipPost_TwoTokens_ReturnsOneZipWithAllFiles()
    {
        var token1 = "20261205_201616_aaaaaaaa";
        var token2 = "20261206_201616_bbbbbbbb";
        File.WriteAllText(Path.Combine(_downloads, $"First_{token1}.mp4"), "video1");
        File.WriteAllText(Path.Combine(_downloads, $"First_{token1}.en.vtt"), "sub1");
        File.WriteAllText(Path.Combine(_downloads, $"Second_{token2}.mp4"), "video2");

        var response = await _client.PostAsJsonAsync("/download-zip", new { tokens = new[] { token1, token2 } });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/zip", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("downloads.zip", response.Content.Headers.ContentDisposition!.FileName);

        var entries = ZipEntryNames(await response.Content.ReadAsByteArrayAsync());
        Assert.Contains($"First_{token1}.mp4", entries);
        Assert.Contains($"First_{token1}.en.vtt", entries);
        Assert.Contains($"Second_{token2}.mp4", entries);
    }

    [Fact]
    public async Task DownloadZipPost_FormTokens_ReturnsZip()
    {
        var token1 = "20261205_201616_cccccccc";
        var token2 = "20261206_201616_dddddddd";
        File.WriteAllText(Path.Combine(_downloads, $"FormOne_{token1}.mp4"), "video1");
        File.WriteAllText(Path.Combine(_downloads, $"FormTwo_{token2}.mp4"), "video2");

        // The History toolbar posts repeated "tokens" form fields.
        using var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("tokens", token1),
            new KeyValuePair<string, string>("tokens", token2),
        });
        var response = await _client.PostAsync("/download-zip", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var entries = ZipEntryNames(await response.Content.ReadAsByteArrayAsync());
        Assert.Contains($"FormOne_{token1}.mp4", entries);
        Assert.Contains($"FormTwo_{token2}.mp4", entries);
    }

    [Fact]
    public async Task DownloadZipPost_SingleToken_UsesTitleZipName()
    {
        var token = "20261207_201616_eeeeeeee";
        File.WriteAllText(Path.Combine(_downloads, $"Solo_{token}.mp4"), "video");

        var response = await _client.PostAsJsonAsync("/download-zip", new { tokens = new[] { token } });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Solo.zip", response.Content.Headers.ContentDisposition!.FileName);
    }

    [Fact]
    public async Task DownloadZipPost_UnknownToken_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/download-zip",
            new { tokens = new[] { "20261205_201616_0000000a" } });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_TraversalToken_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/download-zip",
            new { tokens = new[] { "../../secret" } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_EmptyList_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/download-zip",
            new { tokens = Array.Empty<string>() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_OverCap_ReturnsBadRequest()
    {
        var tokens = Enumerable.Range(0, 51).Select(i => $"20261205_201616_{i:x8}").ToArray();
        var response = await _client.PostAsJsonAsync("/download-zip", new { tokens });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_Multipart_ReturnsUnsupportedMediaType()
    {
        // Multipart is refused before reading (file parts would buffer to disk).
        using var form = new MultipartFormDataContent
        {
            { new StringContent("20261205_201616_5a3ebf16"), "tokens" },
            { new ByteArrayContent(new byte[] { 1, 2, 3 }), "file", "x.bin" }
        };
        var response = await _client.PostAsync("/download-zip", form);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_TextBody_ReturnsUnsupportedMediaType()
    {
        using var content = new StringContent("tokens=20261205_201616_5a3ebf16", System.Text.Encoding.UTF8, "text/plain");
        var response = await _client.PostAsync("/download-zip", content);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task DownloadZipPost_OversizeBody_Returns400Or413Not500()
    {
        // Body far over the 16 KB cap (a single huge invalid "token").
        var response = await _client.PostAsJsonAsync("/download-zip",
            new { tokens = new[] { new string('a', 32 * 1024) } });
        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge,
            $"expected 400/413, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task DownloadZipPost_TooManyFormValues_Returns400Or413Not500()
    {
        // Over the 1024 form-value limit: InvalidDataException must map to a
        // client error, not bubble up as 500.
        var fields = Enumerable.Range(0, 1030)
            .Select(i => new KeyValuePair<string, string>("tokens", $"20261205_201616_{i:x8}"))
            .ToArray();
        using var content = new FormUrlEncodedContent(fields);
        var response = await _client.PostAsync("/download-zip", content);
        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge,
            $"expected 400/413, got {(int)response.StatusCode}");
    }

    [Fact]
    public async Task ApiDownload_InvalidUrl_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new { url = "ftp://x/y" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_InvalidFormat_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new { url = "https://example.com/v", format = "--exec" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_InvalidClipTime_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new { url = "https://example.com/v", clipStart = "abc" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_ClipEndBeforeStart_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new { url = "https://example.com/v", clipStart = "2:00", clipEnd = "1:00" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_UnknownSponsorCategory_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new
        {
            url = "https://example.com/v",
            sponsorBlockMode = "remove",
            sponsorBlockCategories = new[] { "sponsor", "not-a-category" }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_ActiveSponsorBlockWithNoCategories_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new
        {
            url = "https://example.com/v",
            sponsorBlockMode = "remove",
            sponsorBlockCategories = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApiDownload_ValidRequest_ReturnsOk()
    {
        var response = await _client.PostAsJsonAsync("/api/download", new { url = "https://example.com/v" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.Equal("download/test.mp4", doc!.RootElement.GetProperty("url").GetString());
    }

    [Fact]
    public async Task ApiDownload_UsesServerDerivedClientIp_AndKeepsResponseShape()
    {
        using var factory = new WebFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/download")
        {
            Content = JsonContent.Create(new { url = "https://example.com/v", clientIp = "198.51.100.66" })
        };
        request.Headers.Add("X-Forwarded-For", "203.0.113.9");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("203.0.113.9", factory.LastClientIp);

        using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>();
        var root = doc!.RootElement;
        Assert.Equal("download/test.mp4", root.GetProperty("url").GetString());
        Assert.Equal("test.mp4", root.GetProperty("file").GetString());
        Assert.Equal(JsonValueKind.Array, root.GetProperty("subtitles").ValueKind);
    }

    [Fact]
    public async Task ApiDownload_RequestAbortReachesTheDownloadService()
    {
        using var factory = new WebFactory { HoldForCancellation = true };
        using var client = factory.CreateClient();
        using var cts = new CancellationTokenSource();

        var request = client.PostAsJsonAsync("/api/download", new { url = "https://example.com/v" }, cts.Token);
        await factory.ServiceStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        await factory.ServiceAborted.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task ApiDownload_DoesNotRegisterQueueRows()
    {
        using var factory = new WebFactory();
        using var client = factory.CreateClient();
        var registry = factory.Services.GetRequiredService<DownloadJobRegistry>();
        var browserId = new string('A', 64);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/download")
        {
            Content = JsonContent.Create(new { url = "https://example.com/v" })
        };
        request.Headers.Add("Cookie", $"__Host-ytdlp_browser={browserId}");

        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        Assert.Empty(registry.List(DownloadJobOwner.ForBrowser(browserId)));
        Assert.Empty(registry.List(DownloadJobOwner.NewTab()));
    }

    [UnixProcessFact]
    public async Task ApiAndQueuedJobsShareOnePermit_AndCancellationCleansUp()
    {
        using var factory = new RealFactory();
        using var client = factory.CreateClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var runner = factory.Services.GetRequiredService<DownloadJobRunner>();
        var registry = factory.Services.GetRequiredService<DownloadJobRegistry>();
        var limiter = factory.Services.GetRequiredService<DownloadLimiter>();
        var owner = DownloadJobOwner.ForBrowser("browser-a");
        const string Base = "https://example.com/video";

        var apiHold = client.PostAsJsonAsync("/api/download", new { url = Base + "?mode=api" }, timeout.Token);
        await WaitForFile(factory.PathOf("api-ready"), timeout.Token);
        Assert.Empty(registry.List(owner));

        var hold = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = Base + "?mode=hold" })], "192.0.2.7", timeout.Token).Jobs);
        var waiter = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = Base + "?mode=cancel" })], "192.0.2.7", timeout.Token).Jobs);

        using var pollCts = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        pollCts.CancelAfter(TimeSpan.FromSeconds(15));
        await Task.Run(async () =>
        {
            while (true)
            {
                pollCts.Token.ThrowIfCancellationRequested();
                var waiting = runner.List(owner)
                    .Count(job => job.Progress?.StatusMessage == "Waiting for another download to finish...");
                if (waiting >= 2) return;
                await Task.Delay(10, pollCts.Token);
            }
        }, pollCts.Token);
        Assert.Equal(DownloadJobState.Queued, Assert.Single(runner.List(owner), job => job.Id == hold.Id).State);
        Assert.Equal(DownloadJobState.Queued, Assert.Single(runner.List(owner), job => job.Id == waiter.Id).State);
        Assert.False(File.Exists(factory.PathOf("ui-pids")), "a waiter must not launch a process");

        Assert.True(runner.Cancel(owner, waiter.Id));
        Assert.Equal(DownloadJobState.Cancelled, await WaitTerminal(runner, owner, waiter.Id));
        Assert.False(File.Exists(factory.PathOf("ui-pids")), "cancelling a waiter must not launch a process");

        File.WriteAllText(factory.PathOf("api-release"), string.Empty);
        using var apiResponse = await apiHold.WaitAsync(TimeSpan.FromSeconds(15), timeout.Token);
        apiResponse.EnsureSuccessStatusCode();
        await WaitForFile(factory.PathOf("ui-ready"), timeout.Token);
        var partial = Assert.Single(Directory.GetFiles(factory.Downloads, "*.part"));

        Assert.True(runner.Cancel(owner, hold.Id));
        Assert.Equal(DownloadJobState.Cancelled, await WaitTerminal(runner, owner, hold.Id));
        Assert.False(File.Exists(partial), "cancelling a running job must delete its partial file");

        var successor = Assert.Single(runner.Submit(owner,
            [new(new DownloadRequest { Url = Base + "?mode=fast" })], null, timeout.Token).Jobs);
        Assert.Equal(DownloadJobState.Done, await WaitTerminal(runner, owner, successor.Id));
        Assert.False(limiter.IsSaturated);
    }

    [Fact]
    public async Task ApiUpdate_ReturnsOk()
    {
        var response = await _client.PostAsync("/api/update", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<DownloadJobState> WaitTerminal(DownloadJobRunner runner, DownloadJobOwner owner, string id)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            var job = runner.List(owner).FirstOrDefault(item => item.Id == id);
            if (job is null) throw new InvalidOperationException($"Job {id} disappeared.");
            if (job.State is DownloadJobState.Done or DownloadJobState.Failed or DownloadJobState.Cancelled)
                return job.State;
            await Task.Delay(25);
        }
        throw new TimeoutException($"Job {id} did not reach a terminal state.");
    }

    private static async Task WaitForFile(string path, CancellationToken cancellationToken)
    {
        while (!File.Exists(path))
            await Task.Delay(20, cancellationToken);
    }

    public class WebFactory : WebApplicationFactory<Program>, IDisposable
    {
        public string ContentRoot { get; }
        public string DownloadsDir { get; }
        public bool HoldForCancellation { get; init; }
        public TaskCompletionSource ServiceStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ServiceAborted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string? LastClientIp { get; set; }
        private readonly string _fakeYtDlpPath;

        public WebFactory()
        {
            ContentRoot = Path.Combine(Path.GetTempPath(), "yt-dlp_api_" + Guid.NewGuid().ToString("N"));
            DownloadsDir = Path.Combine(ContentRoot, "config", "downloads");
            Directory.CreateDirectory(Path.Combine(ContentRoot, "config", "logs"));
            Directory.CreateDirectory(DownloadsDir);
            Directory.CreateDirectory(Path.Combine(ContentRoot, "config", "keys"));
            Directory.CreateDirectory(Path.Combine(ContentRoot, "config", "cookies"));

            _fakeYtDlpPath = Path.Combine(ContentRoot, "fake-yt-dlp");
            File.WriteAllText(_fakeYtDlpPath, """
                #!/bin/sh
                if [ "$1" = "--version" ]; then echo "2026.11.20"; exit 0; fi
                if [ "$1" = "-U" ]; then echo "yt-dlp is up to date (2026.11.20)"; exit 0; fi
                exit 1
                """.ReplaceLineEndings("\n") + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(_fakeYtDlpPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseContentRoot(ContentRoot);
            builder.ConfigureTestServices(services =>
            {
                foreach (var d in services.Where(s => s.ServiceType == typeof(IDownloadService)).ToArray())
                    services.Remove(d);
                services.AddScoped<IDownloadService>(_ => new StubDownloadService(this));

                services.Configure<YtDlpOptions>(options =>
                {
                    options.ExecutablePath = _fakeYtDlpPath;
                });
            });
        }

        public new void Dispose()
        {
            if (Directory.Exists(ContentRoot))
                Directory.Delete(ContentRoot, recursive: true);
            base.Dispose();
        }

        private sealed class StubDownloadService : IDownloadService
        {
            private readonly WebFactory _owner;

            public StubDownloadService(WebFactory owner) => _owner = owner;

            public async Task<DownloadResult> DownloadAsync(DownloadRequest request, Action<DownloadProgressUpdate>? onProgress = null, CancellationToken cancellationToken = default, string? browserId = null)
            {
                _owner.LastClientIp = request.ClientIp;
                _owner.ServiceStarted.TrySetResult();
                if (_owner.HoldForCancellation)
                {
                    try
                    {
                        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        _owner.ServiceAborted.TrySetResult();
                        throw;
                    }
                }

                return new DownloadResult
                {
                    Success = true,
                    Url = "download/test.mp4",
                    File = "test.mp4"
                };
            }
        }
    }

    public sealed class RealFactory : WebApplicationFactory<Program>
    {
        private const string Script = """
            #!/bin/sh
            set -eu
            root="$(dirname "$0")"
            template=""
            url=""
            while [ "$#" -gt 0 ]; do
              case "$1" in
                -o) template="$2"; shift ;;
                --) shift; url="$1"; break ;;
              esac
              shift
            done
            out="$(printf '%s' "$template" | sed 's/%(title).150B/fixture/; s/%(ext)s/mp4/')"
            case "$url" in
              *mode=api*) touch "$root/api-ready"; while [ ! -f "$root/api-release" ]; do sleep 0.01; done; touch "$out" ;;
              *mode=hold*) printf '%s\n' "$$" >> "$root/ui-pids"; touch "$out.part" "$root/ui-ready"; while [ ! -f "$root/ui-release" ]; do sleep 0.01; done; touch "$out" ;;
              *mode=cancel*) printf '%s\n' "$$" >> "$root/ui-pids"; touch "$out.part"; exec sleep 30 ;;
              *) touch "$out" ;;
            esac
            """;

        public string ContentRoot { get; }
        public string FakePath { get; }

        public RealFactory()
        {
            ContentRoot = Path.Combine(Path.GetTempPath(), "yt-dlp_api_real_" + Guid.NewGuid().ToString("N"));
            foreach (var directory in new[] { "config/downloads", "config/logs", "config/keys", "config/cookies" })
                Directory.CreateDirectory(Path.Combine(ContentRoot, directory));

            FakePath = Path.Combine(ContentRoot, "fake-yt-dlp");
            File.WriteAllText(FakePath, Script.ReplaceLineEndings("\n") + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(FakePath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        public string PathOf(string name) => Path.Combine(ContentRoot, name);
        public string Downloads => Path.Combine(ContentRoot, "config", "downloads");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseContentRoot(ContentRoot);
            builder.ConfigureTestServices(services => services.Configure<YtDlpOptions>(options =>
            {
                options.ExecutablePath = FakePath;
                options.MaxConcurrentDownloads = 1;
            }));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!Directory.Exists(ContentRoot)) return;
            try { Directory.Delete(ContentRoot, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
