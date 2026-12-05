namespace yt_dlp_web.Services;

public sealed class HealthCheckService(string downloadsPath, YtDlpOptions options)
{
    public string[] Check()
    {
        var failed = new List<string>();

        try
        {
            if (!Directory.Exists(downloadsPath))
                throw new DirectoryNotFoundException();

            var probePath = Path.Combine(downloadsPath, $".health-{Guid.NewGuid():N}");
            try
            {
                using (File.Create(probePath)) { }
            }
            finally
            {
                File.Delete(probePath);
            }
        }
        catch
        {
            failed.Add("downloads");
        }

        try
        {
            if (!File.Exists(options.ResolveExecutablePath()))
                failed.Add("yt-dlp");
        }
        catch
        {
            failed.Add("yt-dlp");
        }

        return failed.ToArray();
    }
}
