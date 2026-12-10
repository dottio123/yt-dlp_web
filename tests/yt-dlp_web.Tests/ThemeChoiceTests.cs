using yt_dlp_web.Components.Layout;

namespace yt_dlp_web.Tests;

public class ThemeChoiceTests
{
    [Theory]
    [InlineData("dark", "dark")]
    [InlineData("light", "light")]
    [InlineData("system", "system")]
    [InlineData(null, "dark")]
    [InlineData("", "dark")]
    [InlineData("auto", "dark")]
    [InlineData("DARK", "dark")]
    public void Normalize_KeepsStoredValuesAndDefaultsToDark(string? value, string expected) =>
        Assert.Equal(expected, ThemeChoice.Normalize(value));

    [Theory]
    [InlineData("dark", "Dark")]
    [InlineData("light", "Light")]
    [InlineData("system", "Auto")]
    [InlineData(null, "Dark")]
    public void Label_ShowsAutoForSystem(string? value, string expected) =>
        Assert.Equal(expected, ThemeChoice.Label(value));

    [Theory]
    [InlineData("dark", 1, "light")]
    [InlineData("light", 1, "system")]
    [InlineData("system", 1, "dark")]
    [InlineData("dark", -1, "system")]
    [InlineData("light", -1, "dark")]
    [InlineData("system", -1, "light")]
    [InlineData(null, 1, "light")]
    public void Next_WrapsAround(string? current, int delta, string expected) =>
        Assert.Equal(expected, ThemeChoice.Next(current, delta));

    [Theory]
    [InlineData("dark", "ArrowRight", "light")]
    [InlineData("dark", "ArrowDown", "light")]
    [InlineData("light", "ArrowLeft", "dark")]
    [InlineData("light", "ArrowUp", "dark")]
    [InlineData("system", "ArrowRight", "dark")]
    [InlineData("dark", "ArrowLeft", "system")]
    [InlineData("light", "Home", "dark")]
    [InlineData("light", "End", "system")]
    [InlineData("dark", "Enter", null)]
    [InlineData("dark", " ", null)]
    [InlineData("dark", "Tab", null)]
    [InlineData("dark", null, null)]
    public void MoveFrom_ArrowHomeEndKeys(string? current, string? key, string? expected) =>
        Assert.Equal(expected, ThemeChoice.MoveFrom(current, key));
}
