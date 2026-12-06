using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;

namespace yt_dlp_web.Services;

/// <summary>
/// Computes a short content hash for a wwwroot file once and caches it,
/// so static asset links can carry a cache-busting version query string.
/// </summary>
public interface IFileVersionService
{
    string Version(string webRootRelativePath);
}

public sealed class FileVersionService : IFileVersionService
{
    private readonly IFileProvider _fileProvider;
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public FileVersionService(IFileProvider fileProvider)
    {
        _fileProvider = fileProvider;
    }

    public string Version(string webRootRelativePath)
    {
        if (string.IsNullOrEmpty(webRootRelativePath))
            return string.Empty;

        lock (_lock)
        {
            if (_cache.TryGetValue(webRootRelativePath, out var cached))
                return cached;
        }

        var hash = "0";
        var info = _fileProvider.GetFileInfo(webRootRelativePath);
        if (info.Exists)
        {
            using var stream = info.CreateReadStream();
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(stream);
            hash = Convert.ToHexString(bytes)[..8];
        }

        lock (_lock)
        {
            _cache[webRootRelativePath] = hash;
        }
        return hash;
    }
}
