using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using System.IO.Compression;
using System.Text.Json;
using yt_dlp_web.Components;
using yt_dlp_web.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(o =>
    {
        var options = builder.Configuration.GetSection(YtDlpOptions.SectionName)
            .Get<YtDlpOptions>() ?? new YtDlpOptions();
        o.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(options.EffectiveCircuitRetentionMinutes);
    });

builder.Services.AddHttpContextAccessor();

// Configure logging service — persist logs in the mounted config volume
var contentRoot = builder.Environment.ContentRootPath;
var logsPath = Path.Combine(contentRoot, "config", "logs");
Directory.CreateDirectory(logsPath);
builder.Services.AddSingleton<ILoggingService>(new LoggingService(logsPath));

// Configure download store — persist downloads in the mounted config volume
var downloadStore = new DownloadStore(Path.Combine(contentRoot, "config", "downloads"));
builder.Services.AddSingleton<IDownloadStore>(downloadStore);

// Configure Data Protection to persist keys in the mounted config volume
var keysPath = Path.Combine(contentRoot, "config", "keys");
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
    .SetApplicationName("ytdlp_web");

// Register client info service
builder.Services.AddScoped<IClientInfoService, ClientInfoService>();

// Configure YtDlp options
builder.Services.Configure<YtDlpOptions>(builder.Configuration.GetSection(YtDlpOptions.SectionName));
builder.Services.AddSingleton(sp => new HealthCheckService(
    Path.Combine(contentRoot, "config", "downloads"),
    sp.GetRequiredService<IOptions<YtDlpOptions>>().Value));
builder.Services.AddSingleton(sp => new CookieStore(Path.Combine(contentRoot, "config", "cookies"),
    sp.GetRequiredService<IDataProtectionProvider>(), sp.GetRequiredService<IOptions<YtDlpOptions>>(), TimeProvider.System));
builder.Services.AddSingleton<ICookieStore>(sp => sp.GetRequiredService<CookieStore>());
builder.Services.AddHostedService<CookieSweepService>();
builder.Services.AddHostedService<DownloadCleanupService>();
builder.Services.AddScoped<BrowserCookieSession>();

// Register download limiter
builder.Services.AddSingleton<DownloadLimiter>();

// Register media details (ffprobe) service and process runner
builder.Services.AddSingleton<IMediaDetailsRunner, ProcessMediaDetailsRunner>();
builder.Services.AddSingleton<IMediaDetailsService, MediaDetailsService>();

// Register download service
builder.Services.AddScoped<IDownloadService, DownloadService>();
builder.Services.AddSingleton<DownloadJobRegistry>();
builder.Services.AddSingleton<DownloadJobRunner>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DownloadJobRunner>());
builder.Services.AddSingleton<IMediaPreviewService, MediaPreviewService>();

// Cache-busting versions for wwwroot assets (hashed once at startup)
builder.Services.AddSingleton<IFileVersionService>(sp =>
    new FileVersionService(sp.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider));

// Register circuit connection tracker for browser tab disconnect handling
builder.Services.AddScoped<CircuitConnectionTracker>();
builder.Services.AddScoped<CircuitHandler>(sp => sp.GetRequiredService<CircuitConnectionTracker>());
builder.Services.AddScoped<CircuitHandler, BrowserCookieActivityHandler>();

// Register update service as both hosted service and injectable interface
builder.Services.AddSingleton<IUpdateService, UpdateService>(sp =>
    new UpdateService(
        sp.GetRequiredService<ILoggingService>(),
        sp.GetRequiredService<ILogger<UpdateService>>(),
        sp.GetRequiredService<IOptions<YtDlpOptions>>())
);
builder.Services.AddHostedService(sp => sp.GetRequiredService<IUpdateService>() as UpdateService ?? throw new InvalidOperationException());

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Clear known networks and proxies so it works behind Docker/Caddy
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();
CookieStore.RevokeHistoricalKey(app.Services.GetRequiredService<IKeyManager>(), app.Logger);

app.UseForwardedHeaders();
app.UseRouting();
app.UseMiddleware<BrowserCookieMiddleware>();

// Configure the HTTP request pipeline.
app.UseExceptionHandler("/Error", createScopeForErrors: true);
// HSTS is handled by Caddy; skip UseHsts() and UseHttpsRedirection() inside the container.

// Serve static files normally from wwwroot
app.UseStaticFiles();

// Content type provider for video, audio, and subtitle streaming
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".mp4"] = "video/mp4";
contentTypeProvider.Mappings[".webm"] = "video/webm";
contentTypeProvider.Mappings[".mkv"] = "video/x-matroska";
contentTypeProvider.Mappings[".mp3"] = "audio/mpeg";
contentTypeProvider.Mappings[".m4a"] = "audio/mp4";
contentTypeProvider.Mappings[".aac"] = "audio/aac";
contentTypeProvider.Mappings[".vtt"] = "text/vtt";
contentTypeProvider.Mappings[".srt"] = "text/plain";
contentTypeProvider.Mappings[".webp"] = "image/webp";
contentTypeProvider.Mappings[".webmanifest"] = "application/manifest+json";

// Serve files from the downloads folder under the request path /downloads
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(downloadStore.RootPath),
    RequestPath = "/downloads",
    ContentTypeProvider = contentTypeProvider
});

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/healthz", (HealthCheckService health) =>
{
    var failed = health.Check();
    return failed.Length == 0
        ? Results.Json(new { status = "ok" })
        : Results.Json(new { status = "unhealthy", failed }, statusCode: StatusCodes.Status503ServiceUnavailable);
});

// Minimal API endpoint for /api/download — delegates to IDownloadService
app.MapPost("/api/download", async (DownloadRequest req, IDownloadService downloadService, IClientInfoService clientInfo, IOptions<YtDlpOptions> options, HttpContext ctx) =>
{
    req.ClientIp = clientInfo.GetClientIp();
    if (YtDlpArguments.Validate(req, out _, options.Value.AllowPrivateNetworkUrls) is { } validationError)
        return Results.Problem(validationError, statusCode: StatusCodes.Status400BadRequest);

    var result = await downloadService.DownloadAsync(req, cancellationToken: ctx.RequestAborted);
    if (!result.Success)
        return Results.Problem(result.ErrorMessage);

    return Results.Ok(new
    {
        url = result.Url,
        file = result.File,
        thumbnailUrl = result.ThumbnailUrl,
        thumbnailFile = result.ThumbnailFile,
        subtitles = result.Subtitles.Select(s => new { file = s.File, url = s.Url })
    });
});

// Download endpoint that serves files with Content-Disposition: attachment
app.MapGet("/download/{fileName}", (string fileName, IDownloadStore store) =>
{
    try
    {
        if (!store.TryResolve(fileName, out var fullPath))
            return Results.NotFound();

        if (!File.Exists(fullPath))
            return Results.NotFound();

        var stream = File.OpenRead(fullPath);
        var contentType = contentTypeProvider.TryGetContentType(fileName, out var mime) ? mime : "application/octet-stream";
        return Results.File(stream, contentType, fileName, enableRangeProcessing: true);
    }
    catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
    {
        return Results.NotFound();
    }
});

// Download endpoint that streams a zip of every file in a tokened group
app.MapGet("/download-zip/{token}", async (string token, IDownloadStore store, HttpContext ctx) =>
{
    if (!DownloadZipHelper.IsValidToken(token))
        return Results.BadRequest();

    var groups = DownloadGroups.Group(store.List());
    var group = DownloadZipHelper.FindGroup(groups, token);
    if (group is null)
        return Results.NotFound();

    // ZipArchive writes synchronously; Kestrel forbids sync IO by default.
    // Allow it for this request only.
    var bodyControl = ctx.Features.Get<IHttpBodyControlFeature>();
    if (bodyControl is not null)
        bodyControl.AllowSynchronousIO = true;

    ctx.Response.ContentType = "application/zip";

    // Content-Disposition: FileName (ASCII-only fallback, non-ASCII -> '_') for old clients,
    // FileNameStar (UTF-8) preserves non-ASCII titles (é, 東京, emoji) that Kestrel rejects in headers.
    var (fallback, utf8Name) = DownloadZipHelper.ZipFileNames(group.Title, token);
    var disposition = new ContentDispositionHeaderValue("attachment")
    {
        FileName = fallback,
        FileNameStar = utf8Name
    };
    ctx.Response.Headers.ContentDisposition = disposition.ToString();

    try
    {
        using var zip = new ZipArchive(ctx.Response.Body, ZipArchiveMode.Create, leaveOpen: true);
        foreach (var file in group.Files)
        {
            if (ctx.RequestAborted.IsCancellationRequested)
                return new EmptyResult();
            if (!store.TryResolve(file.Name, out var fullPath) || !File.Exists(fullPath))
                continue;
            var entry = zip.CreateEntry(file.Name, CompressionLevel.NoCompression);
            await using var entryStream = entry.Open();
            await using var fileStream = File.OpenRead(fullPath);
            await fileStream.CopyToAsync(entryStream, ctx.RequestAborted);
        }
    }
    catch (OperationCanceledException)
    {
        // Client aborted mid-zip: return quietly, no unhandled error log.
        return new EmptyResult();
    }
    catch (Exception ex) when (ex is IOException or ObjectDisposedException)
    {
        // Client abort: return quietly. A file-read failure while the client
        // is still connected must abort the response, not end it normally --
        // otherwise the browser saves a zip that is quietly missing data.
        if (!ctx.RequestAborted.IsCancellationRequested)
            ctx.Abort();
        return new EmptyResult();
    }

    return new EmptyResult();
});

// Download endpoint that streams one zip of every file in several tokened
// groups. Accepts JSON {"tokens":[...]} (or a bare JSON array) from API
// callers, and the History toolbar's form post (repeated "tokens" fields) --
// a native form post streams the download with no JS/blob buffering.
// Single-group zips reuse GET /download-zip/{token} above.
app.MapPost("/download-zip", async (HttpContext ctx, IDownloadStore store) =>
{
    // Bound the body before parsing anything: 50 tokens never approach
    // 16 KB, so oversize requests fail (413) instead of being buffered.
    var maxBody = ctx.Features.Get<IHttpMaxRequestBodySizeFeature>();
    if (maxBody is not null)
        maxBody.MaxRequestBodySize = DownloadZipHelper.MaxRequestBodyBytes;

    // Only the toolbar form encoding or JSON; multipart (buffered file
    // parts) and anything else is refused before a byte is read.
    var mediaType = (ctx.Request.ContentType?.Split(';')[0].Trim() ?? string.Empty).ToLowerInvariant();
    var isForm = mediaType == "application/x-www-form-urlencoded";
    var isJson = mediaType == "application/json";
    if (!isForm && !isJson)
        return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

    List<string> tokens;
    try
    {
        if (isForm)
        {
            var form = await ctx.Request.ReadFormAsync(ctx.RequestAborted);
            tokens = form["tokens"].Select(token => token ?? string.Empty).ToList();
        }
        else
        {
            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body, cancellationToken: ctx.RequestAborted);
            var root = doc.RootElement;
            JsonElement array;
            if (root.ValueKind == JsonValueKind.Array)
            {
                array = root;
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                var found = false;
                array = default;
                foreach (var property in root.EnumerateObject())
                {
                    if (string.Equals(property.Name, "tokens", StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.Array)
                    {
                        array = property.Value;
                        found = true;
                        break;
                    }
                }
                if (!found)
                    return Results.BadRequest();
            }
            else
            {
                return Results.BadRequest();
            }

            tokens = new List<string>();
            foreach (var element in array.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.String)
                    return Results.BadRequest();
                tokens.Add(element.GetString()!);
            }
        }
    }
    catch (BadHttpRequestException ex)
    {
        // Oversize body (413 from Kestrel's max-body-size feature) etc.
        return Results.StatusCode(ex.StatusCode);
    }
    catch (InvalidDataException)
    {
        // e.g. form value count over the limit -- a client error, not a 500.
        return Results.BadRequest();
    }
    catch (JsonException)
    {
        return Results.BadRequest();
    }

    // Empty list, over-cap list, or any malformed/traversal token -> 400.
    if (!DownloadZipHelper.TryValidateTokens(tokens, out var distinctTokens))
        return Results.BadRequest();

    var allGroups = DownloadGroups.Group(store.List());
    if (!DownloadZipHelper.TryFindGroups(allGroups, distinctTokens, out var groups))
        return Results.NotFound();

    // ZipArchive writes synchronously; Kestrel forbids sync IO by default.
    var bodyControl = ctx.Features.Get<IHttpBodyControlFeature>();
    if (bodyControl is not null)
        bodyControl.AllowSynchronousIO = true;

    ctx.Response.ContentType = "application/zip";

    var zipTitle = distinctTokens.Count == 1 ? groups[0].Title : "downloads";
    var (fallback, utf8Name) = DownloadZipHelper.ZipFileNames(
        zipTitle, distinctTokens.Count == 1 ? distinctTokens[0] : null);
    var disposition = new ContentDispositionHeaderValue("attachment")
    {
        FileName = fallback,
        FileNameStar = utf8Name
    };
    ctx.Response.Headers.ContentDisposition = disposition.ToString();

    try
    {
        using var zip = new ZipArchive(ctx.Response.Body, ZipArchiveMode.Create, leaveOpen: true);
        foreach (var group in groups)
        {
            foreach (var file in group.Files)
            {
                if (ctx.RequestAborted.IsCancellationRequested)
                    return new EmptyResult();
                // Every file resolves only through the store (no traversal, no symlinks).
                if (!store.TryResolve(file.Name, out var fullPath) || !File.Exists(fullPath))
                    continue;
                var entry = zip.CreateEntry(file.Name, CompressionLevel.NoCompression);
                await using var entryStream = entry.Open();
                await using var fileStream = File.OpenRead(fullPath);
                await fileStream.CopyToAsync(entryStream, ctx.RequestAborted);
            }
        }
    }
    catch (OperationCanceledException)
    {
        return new EmptyResult();
    }
    catch (Exception ex) when (ex is IOException or ObjectDisposedException)
    {
        // As on the GET handler: abort unless the client aborted, so a
        // failed file read never yields a quietly truncated zip.
        if (!ctx.RequestAborted.IsCancellationRequested)
            ctx.Abort();
        return new EmptyResult();
    }

    return new EmptyResult();
});

// API endpoint to list all downloads
app.MapGet("/api/downloads", (IDownloadStore store) =>
{
    try
    {
        return Results.Ok(store.List());
    }
    catch
    {
        return Results.Ok(Array.Empty<DownloadFileInfo>());
    }
});

// API endpoint to delete a download
app.MapDelete("/api/downloads/{fileName}", (string fileName, IDownloadStore store) =>
{
    try
    {
        if (!store.Delete(fileName))
            return Results.BadRequest();

        return Results.Ok();
    }
    catch
    {
        return Results.BadRequest();
    }
});

// API endpoint to delete all downloads
app.MapDelete("/api/downloads", (IDownloadStore store) =>
{
    try
    {
        store.DeleteAll();
        return Results.Ok();
    }
    catch
    {
        return Results.BadRequest();
    }
});

// API endpoint to manually trigger yt-dlp update
app.MapPost("/api/update", async (IUpdateService updateService) =>
{
    try
    {
        var result = await updateService.RunUpdate();
        if (result.Success)
        {
            return Results.Ok(new { success = true, message = result.Message, alreadyLatest = result.AlreadyLatest });
        }
        else
        {
            return Results.BadRequest(new { success = false, message = result.Message });
        }
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.Run();

// A no-op result: we write the zip directly to ctx.Response.Body, so nothing
// more should touch the response (setting status code after it started throws).
sealed class EmptyResult : IResult
{
    public Task ExecuteAsync(HttpContext context) => Task.CompletedTask;
}

public partial class Program { }

// DownloadRequest is now defined in Services/DownloadService.cs
