using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public class DownloadProgressUpdate
{
    public double Percent { get; set; }
    public string? Title { get; set; }
    public string? Speed { get; set; }
    public string? Eta { get; set; }
    public string? DownloadedSize { get; set; }
    public string? TotalSize { get; set; }
    public string StatusMessage { get; set; } = "Initializing...";
    public bool IsIndeterminate { get; set; } = true;
    public bool IsAcquired { get; set; }
}

public class DownloadRequest
{
    public string? Url { get; set; }
    public string? Format { get; set; }
    public string? Quality { get; set; }
    public bool PreferMp4 { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ClientIp { get; set; }
    public bool ExtractAudio { get; set; }
    public string? AudioFormat { get; set; }
    public bool DownloadSubs { get; set; }
    public string? SubLangs { get; set; }
    public bool IncludeThumbnail { get; set; }
    public bool EmbedMetadata { get; set; }
    public bool EmbedChapters { get; set; }
    public bool EmbedThumbnail { get; set; }
    public bool EmbedSubs { get; set; }
    public string? ClipStart { get; set; }
    public string? ClipEnd { get; set; }
    public string SponsorBlockMode { get; set; } = "off";
    public List<string> SponsorBlockCategories { get; set; } = new();
}

public class DownloadFileResult
{
    public string File { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class DownloadResult
{
    public bool Success { get; set; }
    internal bool TimedOut { get; init; }
    public string? ErrorMessage { get; set; }
    public string? ErrorDetails { get; set; }
    public YtDlpErrorCategory? ErrorCategory { get; set; }
    public string? FriendlyError { get; set; }
    public string? ErrorHint { get; set; }
    public string? Warning { get; set; }
    public bool IsSignInError { get; set; }
    public bool SavedCookiesRejected { get; set; }
    public string? Url { get; set; }
    public string? File { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? ThumbnailFile { get; set; }
    public List<DownloadFileResult> Subtitles { get; set; } = new();
}

public interface IDownloadService
{
    Task<DownloadResult> DownloadAsync(DownloadRequest request, Action<DownloadProgressUpdate>? onProgress = null, CancellationToken cancellationToken = default, string? browserId = null);
}

public class DownloadService : IDownloadService
{
    internal const string UnsupportedThumbnailEmbeddingError = "ERROR: Postprocessing: Supported filetypes for thumbnail embedding are: mp3, mkv/mka, ogg/opus/flac, m4a/mp4/m4v/mov";

    internal static bool IsUnsupportedThumbnailEmbeddingError(string output) =>
        output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Contains(UnsupportedThumbnailEmbeddingError, StringComparer.Ordinal);

    // Windows consoles default to a legacy code page, so decoded yt-dlp output
    // (titles above all) arrived as mojibake; force UTF-8 on the .NET readers
    // and on the Python child (which also gets --encoding utf-8 in Build).
    internal static ProcessStartInfo CreateProcessStartInfo(string ytDlpPath, IReadOnlyList<string> args, string? denoPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = ytDlpPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        if (!string.IsNullOrWhiteSpace(denoPath))
        {
            var denoDir = Path.GetDirectoryName(denoPath);
            if (!string.IsNullOrEmpty(denoDir))
            {
                var existingPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
                if (!existingPath.Contains(denoDir, StringComparison.OrdinalIgnoreCase))
                    psi.Environment["PATH"] = $"{denoDir}{Path.PathSeparator}{existingPath}";
            }
        }

        return psi;
    }

    internal Action<Process>? TerminateProcessOverride { get; init; }
    private readonly ILoggingService _logger;
    private readonly string _downloadsPath;
    private readonly string? _denoPath;
    private readonly YtDlpOptions _options;
    private readonly DownloadLimiter _limiter;
    private readonly ICookieStore _cookies;
    private readonly TimeProvider _clock;

    public DownloadService(ILoggingService logger, IDownloadStore store, IOptions<YtDlpOptions> options, DownloadLimiter limiter, ICookieStore cookies,
        TimeProvider? clock = null)
    {
        _logger = logger;
        _downloadsPath = store.RootPath;
        _options = options.Value;
        _denoPath = _options.DenoPath;
        _limiter = limiter;
        _cookies = cookies;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<DownloadResult> DownloadAsync(
        DownloadRequest req,
        Action<DownloadProgressUpdate>? onProgress = null,
        CancellationToken cancellationToken = default,
        string? browserId = null)
    {
        var clientIp = req.ClientIp ?? "Unknown";

        var validationError = YtDlpArguments.Validate(req, out var uri, _options.AllowPrivateNetworkUrls);
        if (validationError != null || uri == null)
        {
            _logger.LogError(validationError ?? "Invalid request", clientIp, "Download");
            return new DownloadResult { Success = false, ErrorMessage = validationError };
        }

        string? spaceError = null;
        if (_options.MinFreeDiskMB > 0)
        {
            try
            {
                spaceError = DiskSpaceGuard.GetErrorMessage(
                    new DriveInfo(_downloadsPath).AvailableFreeSpace, _options.MinFreeDiskMB);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                try
                {
                    _logger.LogError($"Could not check free disk space; continuing without the guard: {ex.Message}", clientIp, "Download");
                }
                catch
                {
                    // A logging failure must not prevent a download when the disk-space check is unavailable.
                }
            }
        }
        if (spaceError != null)
        {
            _logger.LogError(spaceError, clientIp, "Download");
            return new DownloadResult { Success = false, ErrorMessage = spaceError };
        }

        using var activity = browserId == null ? null : _cookies.BeginDownload(browserId);
        const int callerCancelled = 1;
        const int timedOut = 2;
        var cancellationReason = 0;
        using var linkedCts = new CancellationTokenSource();
        using var callerRegistration = cancellationToken.UnsafeRegister(_ => Cancel(callerCancelled), null);
        using var timeout = _options.TimeoutMinutes > 0
            ? new CancellationTokenSource(TimeSpan.FromMinutes(_options.TimeoutMinutes), _clock)
            : null;
        using var timeoutRegistration = timeout?.Token.UnsafeRegister(_ => Cancel(timedOut), null);

        void Cancel(int reason)
        {
            // Cleanup may outlast the timeout or a subsequent caller cancellation.
            if (Interlocked.CompareExchange(ref cancellationReason, reason, 0) == 0)
                linkedCts.Cancel();
        }

        CookieCheckout? checkout = null;
        CancellationTokenSource? attemptCts = null;
        string? activeToken = null;
        var releaseActiveToken = true;
        var permitAcquired = false;
        try
        {
            // Check out cookies before acquiring a download permit, so a request
            // blocked on another download's checkout for the same browser does
            // not consume a permit (or claim to have acquired one) while waiting.
            if (browserId != null && IsYouTube(uri))
            {
                checkout = await _cookies.CheckoutAsync(browserId, linkedCts.Token).ConfigureAwait(false);
                if (checkout != null)
                    attemptCts = CancellationTokenSource.CreateLinkedTokenSource(linkedCts.Token, checkout.Revoked);
            }

            var permitToken = attemptCts?.Token ?? linkedCts.Token;

            if (_limiter.IsSaturated)
            {
                onProgress?.Invoke(new DownloadProgressUpdate
                {
                    Percent = 0,
                    StatusMessage = "Waiting for another download to finish...",
                    IsIndeterminate = true
                });
            }

            try
            {
                await _limiter.WaitAsync(permitToken).ConfigureAwait(false);
                permitAcquired = true;
            }
            catch (OperationCanceledException) when (checkout?.Revoked.IsCancellationRequested == true)
            {
                return new DownloadResult { ErrorMessage = "Download cancelled because your cookies were deleted." };
            }
            // Caller/timeout cancellation while waiting for checkout or a permit
            // propagates to the outer catch, preserving cancellation attribution.

            try
            {
                permitToken.ThrowIfCancellationRequested();
                onProgress?.Invoke(new DownloadProgressUpdate
                {
                    Percent = 0,
                    StatusMessage = "Starting download process...",
                    IsIndeterminate = true,
                    IsAcquired = true
                });

                var jobToken = YtDlpArguments.NewJobToken();
                activeToken = jobToken;
                _limiter.Register(jobToken);

                if (checkout != null)
                {
                    onProgress?.Invoke(new DownloadProgressUpdate { StatusMessage = "Using your cookies" });
                    if (uri.Scheme == "http")
                        uri = new UriBuilder(uri) { Scheme = "https", Port = -1 }.Uri;
                }

                var result = await RunAttemptAsync(uri, jobToken, checkout, permitToken).ConfigureAwait(false);
                if (!result.Success)
                    DeleteJobFiles(jobToken);
                return result;
            }
            catch (OperationCanceledException) when (checkout?.Revoked.IsCancellationRequested == true)
            {
                return new DownloadResult { ErrorMessage = "Download cancelled because your cookies were deleted." };
            }
        }
        catch (OperationCanceledException) when (linkedCts.IsCancellationRequested)
        {
            return Cancelled(clientIp, Volatile.Read(ref cancellationReason) == timedOut);
        }
        finally
        {
            // Release only a permit that was actually acquired: cancellation or
            // revocation while waiting for checkout or a permit must not
            // release (or over-release) one.
            attemptCts?.Dispose();
            checkout?.Dispose();
            if (permitAcquired)
            {
                if (releaseActiveToken && activeToken != null)
                    _limiter.Unregister(activeToken);
                _limiter.Release();
            }
        }

        async Task<DownloadResult> RunAttemptAsync(Uri uri, string jobToken, CookieCheckout? checkout, CancellationToken attemptToken)
        {
            attemptToken.ThrowIfCancellationRequested();
            var cookiesPath = checkout?.Path;
            var outTemplate = YtDlpArguments.OutputTemplate(_downloadsPath, jobToken, YtDlpArguments.ClipSuffix(req));

            var denoPath = !string.IsNullOrWhiteSpace(_denoPath) && File.Exists(_denoPath) ? _denoPath : null;
            var args = YtDlpArguments.Build(req, uri, outTemplate, denoPath, cookiesPath);

            var psi = CreateProcessStartInfo(_options.ResolveExecutablePath(), args, _denoPath);

            Process proc;
            try
            {
                var started = Process.Start(psi);
                if (started is null)
                {
                    var msg = "Failed to start yt-dlp process";
                    _logger.LogError(msg, clientIp, "Download");
                    return new DownloadResult { Success = false, ErrorMessage = msg };
                }
                proc = started;
            }
            catch (Win32Exception ex)
            {
                var msg = $"yt-dlp could not be started at {psi.FileName}: {ex.Message}";
                _logger.LogError(msg, clientIp, "Download");
                return new DownloadResult { Success = false, ErrorMessage = "yt-dlp could not be started" };
            }

            bool monitorOwnsProcess = false;
            try
            {
                using var stopReading = new CancellationTokenSource();
                using var stdout = proc.StandardOutput;
                using var stderr = proc.StandardError;
                var readToken = stopReading.Token;
                var stdOutBuilder = new StringBuilder();
                var stdErrBuilder = new StringBuilder();
                var progressParser = new ProgressParser();
                var outputLock = new object();
                bool signIn = false;
                bool unsupportedLive = false;
                bool unsupportedThumbnailEmbed = false;

                var pipes = Task.WhenAll(
                    Task.Run(() => ReadOutputAsync(stdout, stdOutBuilder, isError: false)),
                    Task.Run(() => ReadOutputAsync(stderr, stdErrBuilder, isError: true)));

                try
                {
                    await proc.WaitForExitAsync(attemptToken).ConfigureAwait(false);
                    try
                    {
                        await pipes.WaitAsync(TimeSpan.FromSeconds(1), attemptToken).ConfigureAwait(false);
                    }
                    catch (TimeoutException)
                    {
                        // A child process may still hold the inherited pipes after yt-dlp exits.
                    }
                    attemptToken.ThrowIfCancellationRequested();
                }
                catch (OperationCanceledException)
                {
                    var termination = Task.Run(async () =>
                    {
                        try
                        {
                            (TerminateProcessOverride ?? KillProcess)(proc);
                        }
                        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or AggregateException)
                        {
                            // Even if killing failed, an eventual exit still releases the quarantine.
                        }
                        await proc.WaitForExitAsync().ConfigureAwait(false);
                        DeleteJobFiles(jobToken);
                    });
                    try
                    {
                        await termination.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is TimeoutException or InvalidOperationException or Win32Exception)
                    {
                        checkout?.QuarantineUntil(termination);
                        releaseActiveToken = false;
                        _ = termination.ContinueWith(_ => _limiter.Unregister(jobToken), TaskScheduler.Default);
                        monitorOwnsProcess = true;
                        _ = DisposeAfterTerminationAsync(proc, termination);
                        _logger.LogError("Could not confirm yt-dlp termination within the cancellation window.", clientIp, "Download");
                    }
                    throw;
                }
                finally
                {
                    stopReading.Cancel();
                }

                string stdOut, stdErr;
                lock (outputLock)
                {
                    stdOut = stdOutBuilder.ToString();
                    stdErr = stdErrBuilder.ToString();
                }

                async Task ReadOutputAsync(StreamReader reader, StringBuilder output, bool isError)
                {
                    try
                    {
                        while (await reader.ReadLineAsync(readToken).ConfigureAwait(false) is { } line)
                        {
                            DownloadProgressUpdate? update;
                            lock (outputLock)
                            {
                                if (readToken.IsCancellationRequested)
                                    return;

                                // Captured in memory only; exposed solely via the sanitized
                                // detail (and, with cookies, the HTTP-only detail). Never logged raw with cookies.
                                output.AppendLine(line);
                                unsupportedLive |= line.Contains("does not pass filter", StringComparison.Ordinal);
                                unsupportedThumbnailEmbed |= req.EmbedThumbnail && IsUnsupportedThumbnailEmbeddingError(line);
                                signIn |= isError && IsSignInDiagnostic(line);
                                update = progressParser.Parse(line, DateTime.UtcNow);
                            }
                            if (update != null && !readToken.IsCancellationRequested)
                            {
                                try
                                {
                                    onProgress?.Invoke(update);
                                }
                                catch
                                {
                                    // Progress observers must not stop pipe draining.
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
                    {
                        // Closing one attempt must not wait for a child that inherited the pipes.
                    }
                }

                var thumbnailWarning = proc.ExitCode != 0 && req.EmbedThumbnail &&
                    unsupportedThumbnailEmbed;
                if (thumbnailWarning)
                {
                    var partialOutput = DownloadOutputLocator.Find(_downloadsPath, jobToken).MediaPath;
                    thumbnailWarning = partialOutput is not null && File.Exists(partialOutput);
                    if (thumbnailWarning)
                    {
                        _logger.LogWarning("Thumbnail could not be embedded in this file type; file kept.", clientIp, "Download");
                    }
                }

                if (proc.ExitCode != 0 && !thumbnailWarning)
                {
                    if (unsupportedLive)
                    {
                        var live = YtDlpErrorClassifier.Classify("no file found");
                        _logger.LogError(live.Message, clientIp, "Download");
                        return new DownloadResult { Success = false, ErrorMessage = live.Message, ErrorDetails = SanitizedErrorDetails($"{stdErr}\n{stdOut}", cookiesPath), FriendlyError = live.Message, ErrorCategory = live.Category, ErrorHint = live.Hint };
                    }

                    // yt-dlp can include cookie data in diagnostics. The classifier only
                    // returns fixed messages (plus an HTTP code), and details are sanitized;
                    // with cookies only the rebuilt HTTP detail is exposed, never raw output.
                    var rawOutput = $"{stdErr}\n{stdOut}";
                    var error = cookiesPath == null ? rawOutput : signIn
                        ? "YouTube still requires sign-in after trying your cookies."
                        : "yt-dlp failed while using your cookies.";
                    var classified = YtDlpErrorClassifier.Classify(rawOutput, signIn);
                    var details = SanitizedDetails(rawOutput, cookiesPath);
                    // Sanitized detail only: raw stderr can carry absolute paths and signed URLs.
                    _logger.LogError(cookiesPath == null ? $"yt-dlp failed: {details ?? classified.Message}" : error, clientIp, "Download");
                    return new DownloadResult
                    {
                        ErrorMessage = classified.Message,
                        ErrorDetails = details,
                        ErrorCategory = classified.Category,
                        FriendlyError = classified.Message,
                        ErrorHint = classified.Hint,
                        IsSignInError = signIn,
                        SavedCookiesRejected = signIn && cookiesPath != null
                    };
                }

                // Find downloaded files by matching the embedded job token
                var located = DownloadOutputLocator.Find(_downloadsPath, jobToken);
                var matchingFile = located.MediaPath;
                var thumbnailFilePath = located.ThumbnailPath;
                var subtitleFiles = located.SubtitlePaths;

                // Subtitles are downloaded for the whole video even when the media is clipped;
                // cut them to the clip so their timeline matches the shortened file. A subtitle
                // that cannot be cut must never fail a finished download.
                if (subtitleFiles.Count > 0 &&
                    ClipRange.TryParse(req.ClipStart, req.ClipEnd, out var clipRange, out _) &&
                    clipRange is not null)
                {
                    foreach (var subtitleFile in subtitleFiles)
                    {
                        var subtitleName = Path.GetFileName(subtitleFile);
                        if (!SubtitleClipper.CanClip(subtitleFile))
                        {
                            _logger.LogWarning($"Subtitle {subtitleName} was not cut to the clip; only WebVTT and SRT files can be shifted.", clientIp, "Download");
                            continue;
                        }

                        try
                        {
                            if (SubtitleClipper.ClipFile(subtitleFile, clipRange.Start, clipRange.End) == SubtitleClipOutcome.Failed)
                            {
                                _logger.LogWarning($"Could not cut subtitle {subtitleName} to the clip; the file is unchanged.", clientIp, "Download");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning($"Could not cut subtitle {subtitleName} to the clip: {ex.Message}", clientIp, "Download");
                        }
                    }
                }

                if (thumbnailWarning && !req.IncludeThumbnail && thumbnailFilePath is not null)
                {
                    try
                    {
                        File.Delete(thumbnailFilePath);
                        thumbnailFilePath = null;
                    }
                    catch (IOException)
                    {
                        _logger.LogWarning("Could not remove the unrequested converted thumbnail image.", clientIp, "Download");
                    }
                    catch (UnauthorizedAccessException)
                    {
                        _logger.LogWarning("Could not remove the unrequested converted thumbnail image.", clientIp, "Download");
                    }
                }

                if (string.IsNullOrEmpty(matchingFile))
                {
                    if (unsupportedLive)
                    {
                        var live = YtDlpErrorClassifier.Classify("no file found");
                        _logger.LogError(live.Message, clientIp, "Download");
                        return new DownloadResult { Success = false, ErrorMessage = live.Message, ErrorDetails = SanitizedErrorDetails($"{stdErr}\n{stdOut}", cookiesPath), FriendlyError = live.Message, ErrorCategory = live.Category, ErrorHint = live.Hint };
                    }

                    var classified = YtDlpErrorClassifier.Classify($"{stdErr}\n{stdOut}", signIn);
                    var details = SanitizedErrorDetails($"{stdErr}\n{stdOut}", cookiesPath);
                    _logger.LogError($"yt-dlp exited without a file: {details ?? classified.Message}", clientIp, "Download");
                    return new DownloadResult { Success = false, ErrorMessage = classified.Message, ErrorDetails = details, ErrorCategory = classified.Category, FriendlyError = classified.Message, ErrorHint = classified.Hint };
                }

                // Verify file exists (with brief retry)
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    if (File.Exists(matchingFile)) break;
                    await Task.Delay(100, attemptToken).ConfigureAwait(false);
                }

                if (!File.Exists(matchingFile))
                {
                    _logger.LogError("Downloaded file could not be found.", clientIp, "Download");
                    return new DownloadResult { Success = false, ErrorMessage = "The downloaded file could not be found" };
                }

                var fileName = Path.GetFileName(matchingFile);
                var publicUrl = $"downloads/{Uri.EscapeDataString(fileName)}";

                // Handle thumbnail
                string? thumbFileName = null;
                string? thumbPublicUrl = null;
                if (!string.IsNullOrEmpty(thumbnailFilePath) && File.Exists(thumbnailFilePath))
                {
                    thumbFileName = Path.GetFileName(thumbnailFilePath);
                    thumbPublicUrl = $"downloads/{Uri.EscapeDataString(thumbFileName)}";
                }

                // Handle subtitles
                var subtitlesList = subtitleFiles.Select(f =>
                {
                    var subName = Path.GetFileName(f);
                    return new DownloadFileResult
                    {
                        File = subName,
                        Url = $"downloads/{Uri.EscapeDataString(subName)}"
                    };
                }).ToList();

                _logger.LogDownload(fileName, clientIp);

                return new DownloadResult
                {
                    Success = true,
                    Url = publicUrl,
                    File = fileName,
                    ThumbnailUrl = thumbPublicUrl,
                    ThumbnailFile = thumbFileName,
                    Subtitles = subtitlesList,
                    Warning = thumbnailWarning ? "Thumbnail could not be embedded in this file type; file kept." : null
                };
            }
            finally
            {
                if (!monitorOwnsProcess)
                    proc.Dispose();
            }
        }
    }

    private static void KillProcess(Process proc)
    {
        try
        {
            proc.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is Win32Exception or AggregateException)
        {
            proc.Kill();
        }
    }

    private static async Task DisposeAfterTerminationAsync(Process proc, Task termination)
    {
        try
        {
            await termination.ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // The checkout remains quarantined when exit cannot be confirmed.
        }
        finally
        {
            proc.Dispose();
        }
    }

    private static string? SanitizedDetails(string rawOutput, string? cookiesPath) =>
        cookiesPath == null ? YtDlpErrorDetails.ExtractDetail(rawOutput) : YtDlpErrorDetails.ExtractHttpDetail(rawOutput);

    private static string? SanitizedErrorDetails(string rawOutput, string? cookiesPath) =>
        cookiesPath == null ? YtDlpErrorDetails.ExtractErrorDetail(rawOutput) : YtDlpErrorDetails.ExtractHttpDetail(rawOutput);

    private DownloadResult Cancelled(string clientIp, bool timedOut)
    {
        var message = timedOut
            ? $"Download timed out after {_options.TimeoutMinutes} minutes"
            : "Download cancelled";
        _logger.LogError(message, clientIp, "Download");
        return new DownloadResult { ErrorMessage = message, TimedOut = timedOut };
    }

    private void DeleteJobFiles(string jobToken)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_downloadsPath, $"*_{jobToken}.*"))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static bool IsYouTube(Uri uri)
    {
        var host = uri.IdnHost.TrimEnd('.');
        return CookieStore.IsDomain(host, "youtube.com") || host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase);
    }

    private static readonly Regex YouTubeError = new(
        @"\AERROR: \[youtube\] [A-Za-z0-9_-]{11}: (?<reason>.+)\z", RegexOptions.CultureInvariant);

    private static readonly string[] SignInReasons =
    [
        "Sign in to confirm your age",
        "Sign in to confirm you're not a bot",
        "Sign in to confirm you’re not a bot",
        "Please sign in",
        "Members-only content",
        "This video is members-only",
        "This video is available to this channel's members",
        "Join this channel to get access to members-only content",
        "This video is age-restricted",
        "This video is private. Sign in if you"
    ];

    internal static bool IsSignInDiagnostic(string line)
    {
        var match = YouTubeError.Match(line);
        if (!match.Success)
            return false;

        var reason = match.Groups["reason"].Value;
        return reason.Contains("Use --cookies-from-browser or --cookies for the authentication", StringComparison.OrdinalIgnoreCase) ||
            SignInReasons.Any(known => reason.StartsWith(known, StringComparison.OrdinalIgnoreCase) &&
            (reason.Length == known.Length || !char.IsLetterOrDigit(reason[known.Length])));
    }
}
