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
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 0);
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
    public async Task ApiUpdate_ReturnsOk()
    {
        var response = await _client.PostAsync("/api/update", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public class WebFactory : WebApplicationFactory<Program>, IDisposable
    {
        public string ContentRoot { get; }
        public string DownloadsDir { get; }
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
                services.AddScoped<IDownloadService, StubDownloadService>();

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
            public Task<DownloadResult> DownloadAsync(DownloadRequest request, Action<DownloadProgressUpdate>? onProgress = null, CancellationToken cancellationToken = default, string? browserId = null)
            {
                return Task.FromResult(new DownloadResult
                {
                    Success = true,
                    Url = "download/test.mp4",
                    File = "test.mp4"
                });
            }
        }
    }
}
