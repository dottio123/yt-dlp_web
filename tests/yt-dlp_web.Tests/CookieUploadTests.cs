using System.Reflection;
using Microsoft.AspNetCore.Components;
using yt_dlp_web.Components;
using yt_dlp_web.Services;

namespace yt_dlp_web.Tests;

public sealed class CookieUploadTests
{
    [Fact]
    public async Task TryAgainWithExistingCookiesFiresStartStopAndNullSubmission()
    {
        var events = new List<string>();
        var upload = new CookieUpload();
        Set(upload, "AllowExisting", true);
        Set(upload, "SubmitLabel", "Try again");
        Set(upload, "UploadingChanged", EventCallback.Factory.Create<bool>(this, value => events.Add($"uploading:{value}")));
        Set(upload, "Submitted", EventCallback.Factory.Create<string?>(this, value => events.Add($"submitted:{value ?? "null"}")));
        Set(upload, "BrowserSession", new BrowserCookieSession { BrowserId = new string('A', 64) });

        await InvokeSubmit(upload);

        Assert.Equal(new[] { "uploading:True", "uploading:False", "submitted:null" }, events);
    }

    [Fact]
    public async Task TryAgainWithoutExistingCookiesDoesNothing()
    {
        var events = new List<string>();
        var upload = new CookieUpload();
        Set(upload, "AllowExisting", false);
        Set(upload, "SubmitLabel", "Try again");
        Set(upload, "UploadingChanged", EventCallback.Factory.Create<bool>(this, value => events.Add($"uploading:{value}")));
        Set(upload, "Submitted", EventCallback.Factory.Create<string?>(this, value => events.Add($"submitted:{value ?? "null"}")));
        Set(upload, "BrowserSession", new BrowserCookieSession { BrowserId = new string('A', 64) });

        await InvokeSubmit(upload);

        Assert.Empty(events);
    }

    private static async Task InvokeSubmit(CookieUpload upload)
    {
        var method = typeof(CookieUpload).GetMethod("Submit", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        await (Task)method!.Invoke(upload, null)!;
    }

    private static void Set(CookieUpload upload, string property, object value)
    {
        var info = typeof(CookieUpload).GetProperty(property,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.NotNull(info);
        info!.SetValue(upload, value);
    }
}
