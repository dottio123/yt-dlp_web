using yt_dlp_web.Components.Home;

namespace yt_dlp_web.Tests;

public sealed class CookieRetryBindingTests
{
    [Fact]
    public void ArmedIdMatchingDisplayedFailureAppliesAndBinds()
    {
        Assert.True(CookieRetryBinding.AppliesToDisplayedFailure("job-x", "job-x"));
        Assert.Equal("job-x", CookieRetryBinding.JobIdToBindAtUploadStart("job-x", "job-x"));
    }

    [Fact]
    public void ArmedIdForAnotherJobDoesNotApplyWhenPrunedFailureIsDisplayed()
    {
        // Job X armed the retry; a restored pruned failure (job Y) is displayed
        // instead. A generic upload started now must bind nothing.
        Assert.False(CookieRetryBinding.AppliesToDisplayedFailure("job-x", "job-y"));
        Assert.Null(CookieRetryBinding.JobIdToBindAtUploadStart("job-x", "job-y"));
    }

    [Theory]
    [InlineData(null, "job-y")]
    [InlineData("job-x", null)]
    [InlineData(null, null)]
    public void MissingArmedOrDisplayedIdNeverAppliesOrBinds(string? armed, string? displayed)
    {
        Assert.False(CookieRetryBinding.AppliesToDisplayedFailure(armed, displayed));
        Assert.Null(CookieRetryBinding.JobIdToBindAtUploadStart(armed, displayed));
    }
}
