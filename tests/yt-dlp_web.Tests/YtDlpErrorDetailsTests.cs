using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class YtDlpErrorDetailsTests
{
    [Theory]
    [InlineData("ERROR: Unable to download webpage: HTTP Error 404: Not Found (caused by <HTTPError 404: 'Not Found'>)", "HTTP Error 404: Not Found")]
    [InlineData("HTTP Error 404: Not Found", "HTTP Error 404: Not Found")]
    [InlineData("HTTP 403 Forbidden", "HTTP Error 403: Forbidden")]
    [InlineData("HTTP Error 503", "HTTP Error 503: Service Unavailable")]
    [InlineData("ERROR: HTTPError 429: Too Many Requests", "HTTP Error 429: Too Many Requests")]
    public void ExtractDetailNormalizesHttpLine(string output, string expected)
    {
        Assert.Equal(expected, YtDlpErrorDetails.ExtractDetail(output));
        Assert.Equal(expected, YtDlpErrorDetails.ExtractHttpDetail(output));
        Assert.Equal(expected, YtDlpErrorDetails.SanitizeLine(output));
    }

    [Fact]
    public void ExtractDetailPicksLastErrorLine()
    {
        var output = string.Join('\n',
            "[download]   10.0% of ~10.00MiB at 1.00MiB/s ETA 00:09",
            "ERROR: first problem https://example.com/watch?v=secret123",
            "ERROR: Unable to download webpage: HTTP Error 404: Not Found (caused by <HTTPError 404: 'Not Found'>)");

        Assert.Equal("HTTP Error 404: Not Found", YtDlpErrorDetails.ExtractDetail(output));
    }

    [Fact]
    public void ExtractDetailStripsPathsUrlsJobTokenAndBrowserId()
    {
        var browserId = "0123456789abcdef0123456789abcdef";
        var output = $"ERROR: Failed to open /config/downloads/20260101_120000_deadbeef_video.mp4 browserId={browserId} https://example.com/v?token=secret : Permission denied";

        var detail = YtDlpErrorDetails.ExtractDetail(output);

        Assert.NotNull(detail);
        Assert.DoesNotContain("config", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("20260101", detail);
        Assert.DoesNotContain("deadbeef", detail);
        Assert.DoesNotContain(browserId, detail);
        Assert.DoesNotContain("example.com", detail);
        Assert.DoesNotContain("secret123", detail);
        Assert.DoesNotContain("://", detail);
        Assert.Contains("Permission denied", detail);
    }

    [Fact]
    public void ExtractDetailStripsWindowsPathsAndGuids()
    {
        var output = @"ERROR: Cannot write C:\Users\someone\Downloads\video.mp4 123e4567-e89b-12d3-a456-426614174000 failed";

        var detail = YtDlpErrorDetails.ExtractDetail(output);

        Assert.NotNull(detail);
        Assert.DoesNotContain("C:", detail);
        Assert.DoesNotContain("someone", detail);
        Assert.DoesNotContain("123e4567", detail);
        Assert.DoesNotContain('\\', detail);
    }

    [Fact]
    public void ExtractDetailStripsRelativePaths()
    {
        var detail = YtDlpErrorDetails.ExtractDetail("ERROR: Cannot open downloads/private/video.mp4 or sub\\folder\\file.txt : denied");

        Assert.NotNull(detail);
        Assert.DoesNotContain("downloads", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("folder", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain('/', detail);
        Assert.DoesNotContain('\\', detail);
    }

    [Fact]
    public void CookieLineYieldsNoGenericDetailButHttpDetailStillSafe()
    {
        var output = "ERROR: --cookies /config/cookies/0123456789abcdef0123456789abcdef.txt could not be read";

        Assert.Null(YtDlpErrorDetails.SanitizeLine(output));
        Assert.Null(YtDlpErrorDetails.ExtractDetail(output));

        var withHttp = output + "\nERROR: Unable to download webpage: HTTP Error 403: Forbidden";
        Assert.Equal("HTTP Error 403: Forbidden", YtDlpErrorDetails.ExtractDetail(withHttp));
        Assert.Equal("HTTP Error 403: Forbidden", YtDlpErrorDetails.ExtractHttpDetail(withHttp));
    }

    [Fact]
    public void ExtractHttpDetailIgnoresNonHttpSecretLines()
    {
        // Cookie-backed diagnostics may carry secrets in prose; only the rebuilt HTTP form is exposed.
        var output = "ERROR: [youtube] abcdefghijk: Sign in to confirm you're not a bot. synthetic-secret";

        Assert.Null(YtDlpErrorDetails.ExtractHttpDetail(output));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[download] 99.9% of file")]
    public void EmptyOrProgressOnlyOutputYieldsNoDetail(string? output)
    {
        Assert.Null(YtDlpErrorDetails.ExtractDetail(output));
        Assert.Null(YtDlpErrorDetails.ExtractHttpDetail(output));
    }

    [Fact]
    public void SanitizeLineRemovesExtractorAndVideoIdPrefix()
    {
        var detail = YtDlpErrorDetails.SanitizeLine("ERROR: [youtube] abcdefghijk: Private video. Sign in if you have access");

        // Exposed detail keeps the reason, drops the per-video id; no path/cookie material may survive.
        Assert.NotNull(detail);
        Assert.DoesNotContain("abcdefghijk", detail);
        Assert.DoesNotContain("cookie", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("://", detail);
    }

    [Fact]
    public void HttpReasonStopsAtLineEnd()
    {
        var output = string.Join('\n',
            "ERROR: unable to download video data: HTTP Error 403: Forbidden",
            "[youtube] dQw4w9WgXcQ: Downloading webpage info and more text after the HTTP line");

        Assert.Equal("HTTP Error 403: Forbidden", YtDlpErrorDetails.ExtractDetail(output));
        Assert.Equal("HTTP Error 403: Forbidden", YtDlpErrorDetails.ExtractHttpDetail(output));
    }

    [Fact]
    public void ExtractHttpDetailPrefersLastErrorOverWarning()
    {
        var output = string.Join('\n',
            "WARNING: [download] Got error: HTTP Error 503: Service Unavailable. Retrying fragment 1/3",
            "ERROR: Unable to download webpage: HTTP Error 404: Not Found");

        Assert.Equal("HTTP Error 404: Not Found", YtDlpErrorDetails.ExtractHttpDetail(output));
    }

    [Fact]
    public void JobTokenAfterTitlePrefixIsStripped()
    {
        var detail = YtDlpErrorDetails.ExtractDetail("ERROR: Cannot open Don't Stop_20261210_120000_abcd1234.part failed");

        Assert.NotNull(detail);
        Assert.DoesNotContain("20261210_120000_abcd1234", detail);
        Assert.DoesNotContain("abcd1234", detail);
        Assert.DoesNotContain("20261210", detail);
    }

    [Fact]
    public void DoubleQuotedPathIsStripped()
    {
        var detail = YtDlpErrorDetails.ExtractDetail("ERROR: Cannot open \"/config/downloads/Don't Stop_20261210_120000_abcd1234.mp4\": Permission denied");

        Assert.NotNull(detail);
        Assert.DoesNotContain("config", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("downloads", detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("20261210", detail);
        Assert.DoesNotContain("abcd1234", detail);
        Assert.Contains("Permission denied", detail);
    }

    [Fact]
    public void ExtractErrorDetailIgnoresOrdinaryProgressLines()
    {
        var progressOnly = string.Join('\n',
            "[download] Downloading m3u8 information",
            "Downloading m3u8 information");

        Assert.Null(YtDlpErrorDetails.ExtractErrorDetail(progressOnly));

        var withError = progressOnly + "\nERROR: Unable to download webpage: HTTP Error 404: Not Found";
        Assert.Equal("HTTP Error 404: Not Found", YtDlpErrorDetails.ExtractErrorDetail(withError));
    }

    [Fact]
    public void ExtractDetailFallsBackToLastLineWithoutErrorTag()
    {
        var output = "some progress\nUnable to download webpage: HTTP Error 502: Bad Gateway";

        Assert.Equal("HTTP Error 502: Bad Gateway", YtDlpErrorDetails.ExtractDetail(output));
    }
}
