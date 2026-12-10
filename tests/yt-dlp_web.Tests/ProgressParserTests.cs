namespace yt_dlp_web.Tests;

using System.Globalization;
using yt_dlp_web.Services;

public class ProgressParserTests
{
    private readonly DateTime _t0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Parse_UsesEstimateWhenTotalIsNA()
    {
        var parser = new ProgressParser();
        var update = parser.Parse("download-progress: 50.0%|       N/A|  10.00MiB|  1.00MiB/s|00:05|Sample", _t0);

        Assert.NotNull(update);
        Assert.Equal(50.0, update.Percent);
        Assert.Equal("10.00MiB", update.TotalSize);
        Assert.Equal("5.0 MiB", update.DownloadedSize);
        Assert.Equal("1.00MiB/s", update.Speed);
        Assert.Equal("00:05", update.Eta);
        Assert.False(update.IsIndeterminate);
    }

    [Fact]
    public void Parse_PrefersExactTotal()
    {
        var parser = new ProgressParser();
        var update = parser.Parse("download-progress: 25.0%|  20.00MiB|  19.00MiB|  1.00MiB/s|00:05|Sample", _t0);

        Assert.NotNull(update);
        Assert.Equal(25.0, update.Percent);
        Assert.Equal("20.00MiB", update.TotalSize);
        Assert.Equal("5.0 MiB", update.DownloadedSize);
    }

    [Fact]
    public void Parse_AllSizesMissing()
    {
        var parser = new ProgressParser();
        var update = parser.Parse("download-progress: 10.0%|       N/A|       N/A|  1.00MiB/s|00:05|Sample", _t0);

        Assert.NotNull(update);
        Assert.Null(update.TotalSize);
        Assert.Null(update.DownloadedSize);
    }

    [Fact]
    public void Parse_UnknownSpeedIsNull()
    {
        var parser = new ProgressParser();
        var update = parser.Parse("download-progress: 10.0%|       N/A|  10.00MiB|Unknown B/s|NA|Sample", _t0);

        Assert.NotNull(update);
        Assert.Null(update.Speed);
        Assert.Null(update.Eta);
    }

    [Fact]
    public void Parse_ThrottlesSmallFastChanges()
    {
        var parser = new ProgressParser();

        var update1 = parser.Parse("download-progress: 10.0%|       N/A|  10.00MiB|  1.00MiB/s|00:05|Sample", _t0);
        Assert.NotNull(update1);

        var update2 = parser.Parse("download-progress: 10.1%|       N/A|  10.00MiB|  1.00MiB/s|00:05|Sample", _t0.AddMilliseconds(100));
        Assert.Null(update2);

        var update3 = parser.Parse("download-progress:100.0%|       N/A|  10.00MiB|  1.00MiB/s|00:05|Sample", _t0.AddMilliseconds(150));
        Assert.NotNull(update3);
        Assert.Equal("00:00", update3.Eta);
    }

    [Fact]
    public void Parse_StageLines()
    {
        var parser = new ProgressParser();

        var updateMerger = parser.Parse("[Merger] Merging formats into \"x.mkv\"", _t0);
        Assert.NotNull(updateMerger);
        Assert.Equal(95.0, updateMerger.Percent);

        var updateExtract = parser.Parse("[ExtractAudio] Destination: x.mp3", _t0);
        Assert.NotNull(updateExtract);
        Assert.Equal(92.0, updateExtract.Percent);
    }

    [Theory]
    [InlineData("NaN%|10MiB|N/A|1MiB/s|00:05|Sample")]
    [InlineData("101%|10MiB|N/A|1MiB/s|00:05|Sample")]
    [InlineData("25%%|10MiB|N/A|1MiB/s|00:05|Sample")]
    [InlineData("25%|10MiB|N/A|1MiB/s|00:05")]
    public void Parse_RejectsMalformedProgressRecord(string fields) =>
        Assert.Null(new ProgressParser().Parse("download-progress:" + fields, _t0));

    [Fact]
    public void Parse_NeverReturnsUnvalidatedText()
    {
        var update = Assert.IsType<DownloadProgressUpdate>(new ProgressParser().Parse(
            "download-progress:25%|10MiB cookie-value|N/A|1MiB/s cookie-value|00:05 cookie-value|T", _t0));

        Assert.Null(update.TotalSize);
        Assert.Null(update.DownloadedSize);
        Assert.Null(update.Speed);
        Assert.Null(update.Eta);
        Assert.Equal("Downloading media...", update.StatusMessage);
    }

    [Fact]
    public void Parse_ProgressCarriesTitleAndKeepsFields()
    {
        var parser = new ProgressParser();

        var update = Assert.IsType<DownloadProgressUpdate>(parser.Parse(
            "download-progress: 25.0%|  20.00MiB|  19.00MiB|  1.00MiB/s|00:05|My Great Video", _t0));
        Assert.Equal("My Great Video", update.Title);
        Assert.False(update.TitleOnly);
        Assert.Equal(25.0, update.Percent);
        Assert.Equal("5.0 MiB", update.DownloadedSize);
        Assert.Equal("1.00MiB/s", update.Speed);

        var stage = Assert.IsType<DownloadProgressUpdate>(parser.Parse("[Merger] Merging formats into \"x.mkv\"", _t0));
        Assert.Equal("My Great Video", stage.Title);
        Assert.Equal(95.0, stage.Percent);
    }

    [Fact]
    public void Parse_TitleWithPipesAndColonsStaysWhole()
    {
        var update = Assert.IsType<DownloadProgressUpdate>(new ProgressParser().Parse(
            "download-progress: 50.0%|10.00MiB|N/A|1.00MiB/s|00:05|Artist: Part 1 | Part 2 | Final", _t0));

        Assert.Equal("Artist: Part 1 | Part 2 | Final", update.Title);
        Assert.Equal(50.0, update.Percent);
    }

    [Fact]
    public void Parse_ProgressTitleIsSanitizedAndBounded()
    {
        var update = Assert.IsType<DownloadProgressUpdate>(new ProgressParser().Parse(
            "\x1B[31mdownload-progress: 10.0%|10MiB|N/A|1MiB/s|00:05|  Tabbed\tTitle with \u0007bell  \x1B[0m", _t0));

        Assert.Equal("Tabbed Title with  bell", update.Title);
        Assert.True(Assert.IsType<DownloadProgressUpdate>(new ProgressParser().Parse(
            "download-progress: 10.0%|10MiB|N/A|1MiB/s|00:05|" + new string('a', 400), _t0)).Title!.Length <= 300);
    }

    [Theory]
    [InlineData("download-progress: 10.0%|10MiB|N/A|1MiB/s|00:05|")]
    [InlineData("download-progress: 10.0%|10MiB|N/A|1MiB/s|00:05|NA")]
    public void Parse_MissingTitleLeavesItNull(string line)
    {
        var update = Assert.IsType<DownloadProgressUpdate>(new ProgressParser().Parse(line, _t0));
        Assert.Null(update.Title);
        Assert.Equal(10.0, update.Percent);
    }

    [Fact]
    public void Parse_UsesInvariantCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var parser = new ProgressParser();
            var update = parser.Parse("download-progress: 50.0%|       N/A|  10.00MiB|  1.00MiB/s|00:05|Sample", _t0);

            Assert.NotNull(update);
            Assert.Equal("5.0 MiB", update.DownloadedSize);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
