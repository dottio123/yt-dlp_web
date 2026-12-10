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
    public void FirstClick_ArmsWithoutDeleting()
    {
        var confirm = new CookieDeleteConfirm();

        Assert.Equal(CookieDeleteClick.Armed, confirm.Click(T0));
        Assert.True(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void SecondClickWithinWindow_ConfirmsAndDisarms()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.Click(T0);

        Assert.Equal(CookieDeleteClick.Confirmed, confirm.Click(T0 + TimeSpan.FromSeconds(4.999)));
        Assert.False(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void ClickAtWindowEnd_RearmsInsteadOfConfirming()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.Click(T0);

        Assert.Equal(CookieDeleteClick.Armed, confirm.Click(T0 + CookieDeleteConfirm.ConfirmWindow));
        Assert.True(confirm.IsAwaitingConfirmation);
        Assert.Equal(CookieDeleteClick.Confirmed, confirm.Click(T0 + CookieDeleteConfirm.ConfirmWindow + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void ClickAfterWindow_RearmsInsteadOfDeleting()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.Click(T0);

        Assert.Equal(CookieDeleteClick.Armed, confirm.Click(T0 + TimeSpan.FromMinutes(1)));
        Assert.True(confirm.IsAwaitingConfirmation);
    }

    [Fact]
    public void ExpireIfStale_DisarmsOnlyAtOrAfterWindow()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.Click(T0);

        Assert.False(confirm.ExpireIfStale(T0 + TimeSpan.FromSeconds(4.999)));
        Assert.True(confirm.IsAwaitingConfirmation);

        Assert.True(confirm.ExpireIfStale(T0 + TimeSpan.FromSeconds(5)));
        Assert.False(confirm.IsAwaitingConfirmation);
        Assert.False(confirm.ExpireIfStale(T0 + TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void Cancel_DisarmsSoNextClickArmsAgain()
    {
        var confirm = new CookieDeleteConfirm();
        confirm.Click(T0);
        confirm.Cancel();

        Assert.False(confirm.IsAwaitingConfirmation);
        Assert.Equal(CookieDeleteClick.Armed, confirm.Click(T0 + TimeSpan.FromSeconds(1)));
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
