using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class HistoricalKeyTests
{
    [Fact]
    public void StartupRevokesOnlyTheHistoricalKeyAndOnlyOnce()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            Guid otherId;
            using (var seed = CreateServices())
            {
                var manager = seed.GetRequiredService<IKeyManager>();
                var now = DateTimeOffset.UtcNow;
                var historical = manager.CreateNewKey(now.AddDays(-1), now.AddDays(20));
                otherId = manager.CreateNewKey(now.AddDays(-2), now.AddDays(20)).KeyId;
                var original = Path.Combine(directory.FullName, $"key-{historical.KeyId}.xml");
                var fixture = XElement.Load(original);
                fixture.SetAttributeValue("id", CookieStore.HistoricalKeyId);
                fixture.Save(Path.Combine(directory.FullName, $"key-{CookieStore.HistoricalKeyId}.xml"));
                File.Delete(original);
            }

            string legacyCiphertext;
            using (var before = CreateServices())
                legacyCiphertext = before.GetRequiredService<IDataProtectionProvider>().CreateProtector("test").Protect("legacy fixture");

            using var app = CreateServices();
            var keys = app.GetRequiredService<IKeyManager>();
            var protector = app.GetRequiredService<IDataProtectionProvider>().CreateProtector("test");
            CookieStore.RevokeHistoricalKey(keys, NullLogger.Instance);
            CookieStore.RevokeHistoricalKey(keys, NullLogger.Instance);
            Assert.True(Assert.Single(keys.GetAllKeys(), key => key.KeyId == CookieStore.HistoricalKeyId).IsRevoked);
            Assert.False(Assert.Single(keys.GetAllKeys(), key => key.KeyId == otherId).IsRevoked);
            Assert.Single(directory.GetFiles("revocation-*.xml"));
            Assert.ThrowsAny<CryptographicException>(() => protector.Unprotect(legacyCiphertext));
            Assert.Equal("fixture", protector.Unprotect(protector.Protect("fixture")));

            ServiceProvider CreateServices()
            {
                var services = new ServiceCollection();
                services.AddLogging().AddDataProtection().PersistKeysToFileSystem(directory);
                return services.BuildServiceProvider();
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
