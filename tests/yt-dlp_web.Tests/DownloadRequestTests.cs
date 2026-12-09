using System.Text.Json;
using Xunit;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public class DownloadRequestTests
{
    [Fact]
    public void DownloadRequest_IgnoresClientIpFromJson()
    {
        var json = "{\"url\":\"https://example.com/v\",\"clientIp\":\"6.6.6.6\"}";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var request = JsonSerializer.Deserialize<DownloadRequest>(json, options);

        Assert.NotNull(request);
        Assert.Equal("https://example.com/v", request.Url);
        Assert.Null(request.ClientIp);
    }

    [Fact]
    public void DownloadRequest_BindsClipAndSponsorBlockFieldsFromJson()
    {
        var json = "{\"url\":\"https://example.com/v\",\"clipStart\":\"1:30\",\"clipEnd\":\"2:05\"," +
            "\"sponsorBlockMode\":\"mark\",\"sponsorBlockCategories\":[\"sponsor\",\"intro\"]}";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var request = JsonSerializer.Deserialize<DownloadRequest>(json, options);

        Assert.NotNull(request);
        Assert.Equal("1:30", request.ClipStart);
        Assert.Equal("2:05", request.ClipEnd);
        Assert.Equal("mark", request.SponsorBlockMode);
        Assert.Equal(new[] { "sponsor", "intro" }, request.SponsorBlockCategories);
    }

    [Fact]
    public void DownloadRequest_DefaultsSponsorBlockToOff()
    {
        var json = "{\"url\":\"https://example.com/v\"}";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var request = JsonSerializer.Deserialize<DownloadRequest>(json, options);

        Assert.NotNull(request);
        Assert.Equal("off", request.SponsorBlockMode);
        Assert.Empty(request.SponsorBlockCategories);
    }
}
