namespace yt_dlp_web.Components.Layout;

/// <summary>
/// The three sidebar theme choices. Values are the stored
/// <c>yt_dlp_theme</c> localStorage values used by wwwroot/theme.js
/// ("system" is shown to the user as "Auto").
/// </summary>
public static class ThemeChoice
{
    public const string Dark = "dark";
    public const string Light = "light";
    public const string System = "system";

    private static readonly string[] Order = [Dark, Light, System];

    /// <summary>Unknown/missing values fall back to dark, matching theme.js.</summary>
    public static string Normalize(string? value) => value switch
    {
        Light => Light,
        System => System,
        _ => Dark
    };

    public static string Label(string? value) => Normalize(value) switch
    {
        Light => "Light",
        System => "Auto",
        _ => "Dark"
    };

    public static string AriaLabel(string? value) => Normalize(value) switch
    {
        Light => "Light theme",
        System => "Auto theme (follow system)",
        _ => "Dark theme"
    };

    public static int IndexOf(string? value) => Array.IndexOf(Order, Normalize(value));

    public static string At(int index) => Order[((index % Order.Length) + Order.Length) % Order.Length];

    public static string Next(string? current, int delta) => At(IndexOf(current) + delta);

    /// <summary>
    /// Radio-group keyboard behaviour: arrows move (wrapping) and select,
    /// Home/End jump to the first/last choice. Returns null for keys the
    /// radiogroup does not handle.
    /// </summary>
    public static string? MoveFrom(string? current, string? key) => key switch
    {
        "ArrowRight" or "ArrowDown" => Next(current, 1),
        "ArrowLeft" or "ArrowUp" => Next(current, -1),
        "Home" => Dark,
        "End" => System,
        _ => null
    };
}
