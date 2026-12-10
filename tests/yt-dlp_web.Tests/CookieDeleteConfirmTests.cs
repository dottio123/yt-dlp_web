using Xunit;
using yt_dlp_web.Components.Pages;

namespace yt_dlp_web.Tests;

public class CookieDeleteConfirmTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ConfirmWindow_IsFiveSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), CookieDeleteConfirm.ConfirmWindow);
    }

    [Fact]
    public void RequestConfirmation_ArmsWithoutConfirming()
    {
        var confirm = new CookieDeleteConfirm();

        confirm.RequestConfirmation(T0);

        Assert.True(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void RepeatedRequestConfirmation_NeverConfirms()
    {
        var confirm = new CookieDeleteConfirm();

        confirm.RequestConfirmation(T0);
        confirm.RequestConfirmation(T0 + TimeSpan.FromSeconds(1));
        confirm.RequestConfirmation(T0 + TimeSpan.FromSeconds(2));

        // Still only armed: deletion needs the separate explicit confirm.
        Assert.True(confirm.IsAwaitingConfirmation);

        // The window runs from the latest arm, and an explicit confirm inside it works.
        Assert.True(confirm.TryConfirm(T0 + TimeSpan.FromSeconds(2) + TimeSpan.FromSeconds(4.999)));
        Assert.False(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void TryConfirm_WhenNotArmed_ReturnsFalse()
    {
        var confirm = new CookieDeleteConfirm();

        Assert.False(confirm.TryConfirm(T0));
        Assert.False(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void TryConfirm_WithinWindow_ConfirmsOnceAndDisarms()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.RequestConfirmation(T0);

        Assert.True(confirm.TryConfirm(T0 + TimeSpan.FromSeconds(4.999)));
        Assert.False(confirm.IsAwaitingConfirmation);
        Assert.False(confirm.TryConfirm(T0 + TimeSpan.FromSeconds(4.999)));
    }

    [Fact]
    public void TryConfirm_AtWindowEnd_ReturnsFalseAndDisarms()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.RequestConfirmation(T0);

        Assert.False(confirm.TryConfirm(T0 + CookieDeleteConfirm.ConfirmWindow));
        Assert.False(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void TryConfirm_AfterWindow_ReturnsFalseAndDisarms()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.RequestConfirmation(T0);

        Assert.False(confirm.TryConfirm(T0 + TimeSpan.FromMinutes(1)));
        Assert.False(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void ExpireIfStale_DisarmsOnlyAtOrAfterWindow()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.RequestConfirmation(T0);

        Assert.False(confirm.ExpireIfStale(T0 + TimeSpan.FromSeconds(4.999)));
        Assert.True(confirm.IsAwaitingConfirmation);

        Assert.True(confirm.ExpireIfStale(T0 + TimeSpan.FromSeconds(5)));
        Assert.False(confirm.IsAwaitingConfirmation);
        Assert.False(confirm.ExpireIfStale(T0 + TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Cancel_DisarmsSoConfirmFailsUntilRearmed()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.RequestConfirmation(T0);
        confirm.Cancel();

        Assert.False(confirm.IsAwaitingConfirmation);
        Assert.False(confirm.TryConfirm(T0 + TimeSpan.FromSeconds(1)));

        confirm.RequestConfirmation(T0 + TimeSpan.FromSeconds(1));
        Assert.True(confirm.IsAwaitingConfirmation);
        Assert.True(confirm.TryConfirm(T0 + TimeSpan.FromSeconds(2)));
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    public void HomeUseCookiesOn_SavedValueWinsElseStoredCookiesRule(bool? saved, bool hasStoredCookies, bool expected)
    {
        Assert.Equal(expected, CookieDeleteConfirm.HomeUseCookiesOn(saved, hasStoredCookies));
    }
}
