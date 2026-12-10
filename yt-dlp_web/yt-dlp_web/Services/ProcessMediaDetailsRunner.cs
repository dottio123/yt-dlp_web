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

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);

        try
        {
            var outputTask = proc.StandardOutput.ReadToEndAsync(linked.Token);
            var errorTask = proc.StandardError.ReadToEndAsync(linked.Token);
            await Task.WhenAll(outputTask, errorTask);
            await proc.WaitForExitAsync(linked.Token);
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
