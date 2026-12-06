using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace yt_dlp_web.Services;

public class UpdateResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool AlreadyLatest { get; set; }
}

public sealed record UpdateStatus(string? Version, DateTimeOffset? LastUpdateUtc, string? LastResult, string? LastReason)
{
    public string ToDisplayText(DateTimeOffset? now = null) => UpdateStatusFormatter.Format(this, now ?? DateTimeOffset.UtcNow);
}

public static class UpdateStatusFormatter
{
    public static string? ParseVersionOutput(string? output) =>
        output?.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    public static string Format(UpdateStatus status, DateTimeOffset now)
    {
        var text = $"yt-dlp {status.Version ?? "version unavailable"}";
        if (status.LastUpdateUtc is not { } updatedAt)
            return $"{text} · not yet updated";

        var age = now - updatedAt;
        var elapsed = age.TotalMinutes < 1 ? "just now"
            : age.TotalHours < 1 ? $"{(int)age.TotalMinutes} min ago"
            : age.TotalDays < 1 ? $"{(int)age.TotalHours} h ago"
            : $"{(int)age.TotalDays} d ago";

        return status.LastResult switch
        {
            "failed" => $"{text} · last update failed{(string.IsNullOrWhiteSpace(status.LastReason) ? "" : $": {status.LastReason}")}",
            "already up to date" => $"{text} · checked {elapsed}",
            _ => $"{text} · updated {elapsed}"
        };
    }
}

public interface IUpdateService
{
    UpdateStatus Status { get; }
    event Action? StatusChanged;
    Task<UpdateResult> RunUpdate();
}

public class UpdateService : BackgroundService, IUpdateService
{
    private readonly ILoggingService _logger;
    private readonly ILogger<UpdateService> _log;
    private readonly YtDlpOptions _options;
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private UpdateStatus _status = new(null, null, null, null);

    public UpdateStatus Status => Volatile.Read(ref _status);
    public event Action? StatusChanged;

    public UpdateService(ILoggingService logger, ILogger<UpdateService> log, IOptions<YtDlpOptions> options)
    {
        _logger = logger;
        _log = log;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshVersionAsync();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.Now;
                var delay = now.Date.AddDays(1) - now;
                _log.LogInformation("Next yt-dlp update scheduled in {DelayHours:F1} hours", delay.TotalHours);
                await Task.Delay(delay, stoppingToken);
                await RunUpdate();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error in update service: {ex.Message}", relatedType: "Update");
                _log.LogError(ex, "Error in update service");
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public async Task<UpdateResult> RunUpdate()
    {
        if (!await _runLock.WaitAsync(0))
            return new UpdateResult { Success = false, Message = "An update is already running" };

        try
        {
            string? reason = null;
            try
            {
                var ytDlpPath = _options.ResolveExecutablePath();
                if (!File.Exists(ytDlpPath))
                    return await FinishUpdate(new UpdateResult { Success = false, Message = "yt-dlp executable not found" }, "failed");

                _log.LogInformation("Starting yt-dlp update...");
                var psi = new ProcessStartInfo { FileName = ytDlpPath, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                psi.ArgumentList.Add("-U");

                using var proc = Process.Start(psi);
                if (proc is null)
                    return await FinishUpdate(new UpdateResult { Success = false, Message = "Failed to start update process" }, "failed");

                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
                Task<string> outTask, errTask;
                try
                {
                    outTask = proc.StandardOutput.ReadToEndAsync(timeout.Token);
                    errTask = proc.StandardError.ReadToEndAsync(timeout.Token);
                    await Task.WhenAll(outTask, errTask);
                    await proc.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                {
                    try { proc.Kill(entireProcessTree: true); } catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                    using var killTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    try { await proc.WaitForExitAsync(killTimeout.Token); } catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException) { }
                    return await FinishUpdate(new UpdateResult { Success = false, Message = "yt-dlp update timed out" }, "failed");
                }
                var stdOut = await outTask;
                var stdErr = await errTask;
                var output = stdOut + stdErr;

                if (proc.ExitCode != 0)
                {
                    reason = $"exit code {proc.ExitCode}";
                    _log.LogWarning("yt-dlp update failed with {ExitCode}: {Error}", proc.ExitCode, stdErr);
                    return await FinishUpdate(new UpdateResult { Success = false, Message = reason }, "failed");
                }

                var alreadyLatest = output.Contains("is up to date", StringComparison.OrdinalIgnoreCase);
                var updated = output.Contains("Updated yt-dlp to", StringComparison.OrdinalIgnoreCase);
                var message = alreadyLatest ? "yt-dlp is up to date" : updated ? "yt-dlp updated successfully" : "yt-dlp update completed";
                var resultName = alreadyLatest ? "already up to date" : "updated";
                _logger.LogUpdate(message, true);
                _log.LogInformation("yt-dlp update completed successfully");
                return await FinishUpdate(new UpdateResult { Success = true, Message = message, AlreadyLatest = alreadyLatest }, resultName);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                reason = "yt-dlp could not be started";
                return await FinishUpdate(new UpdateResult { Success = false, Message = reason }, "failed");
            }
            catch (Exception ex)
            {
                reason = "unexpected update error";
                _log.LogError(ex, "Error running yt-dlp update");
                return await FinishUpdate(new UpdateResult { Success = false, Message = reason }, "failed");
            }
        }
        finally
        {
            _runLock.Release();
        }
    }

    private async Task<UpdateResult> FinishUpdate(UpdateResult result, string? resultName)
    {
        await RefreshVersionAsync();
        var reason = result.Success ? null : result.Message;
        Volatile.Write(ref _status, new UpdateStatus(_status.Version, DateTimeOffset.UtcNow, resultName, reason));
        NotifyStatusChanged();
        if (!result.Success)
            _logger.LogError($"yt-dlp update failed: {reason}", relatedType: "Update");
        return result;
    }

    private async Task RefreshVersionAsync()
    {
        try
        {
            var psi = new ProcessStartInfo { FileName = _options.ResolveExecutablePath(), UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            psi.ArgumentList.Add("--version");
            using var proc = Process.Start(psi);
            if (proc is null)
                return;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            Task<string> outTask;
            try
            {
                outTask = proc.StandardOutput.ReadToEndAsync(timeout.Token);
                var errTask = proc.StandardError.ReadToEndAsync(timeout.Token);
                await Task.WhenAll(outTask, errTask);
                await proc.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                try { proc.Kill(entireProcessTree: true); } catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                using var killTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                try { await proc.WaitForExitAsync(killTimeout.Token); } catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException) { }
                return;
            }
            if (proc.ExitCode == 0)
            {
                Volatile.Write(ref _status, _status with { Version = UpdateStatusFormatter.ParseVersionOutput(await outTask) });
                NotifyStatusChanged();
            }
        }
        catch (OperationCanceledException)
        {
            // A stuck version command must not hold startup or update completion indefinitely.
        }
        catch (Exception ex)
        {
            _log.LogDebug(ex, "Could not read yt-dlp version");
        }
    }

    private void NotifyStatusChanged()
    {
        foreach (Action subscriber in StatusChanged?.GetInvocationList() ?? [])
            try { subscriber(); } catch (Exception ex) { _log.LogDebug(ex, "Update status subscriber failed"); }
    }
}
