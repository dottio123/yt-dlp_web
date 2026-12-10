namespace yt_dlp_web.Services;

using System.ComponentModel;
using System.Diagnostics;

public sealed class ProcessMediaDetailsRunner : IMediaDetailsRunner
{
    public async Task<string?> RunAsync(string executable, IReadOnlyList<string> arguments, CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
            return null;

        var psi = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (var arg in arguments)
            psi.ArgumentList.Add(arg);

        using var proc = Process.Start(psi);
        if (proc is null)
            return null;

        try
        {
            var outputTask = proc.StandardOutput.ReadToEndAsync(ct);
            var errorTask = proc.StandardError.ReadToEndAsync(ct);
            await Task.WhenAll(outputTask, errorTask);
            await proc.WaitForExitAsync(ct);

            // A non-zero exit means ffprobe failed to probe the file; surface no details.
            if (proc.ExitCode != 0)
                return null;

            return await outputTask;
        }
        catch (OperationCanceledException)
        {
            try
            {
                proc.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }

            try
            {
                using var killTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await proc.WaitForExitAsync(killTimeout.Token);
            }
            catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException) { }

            return null;
        }
    }
}
