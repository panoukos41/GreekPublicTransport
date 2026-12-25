using Android.Content;

namespace GPT.UI.Android.Common;

/// <summary>
/// Opens web links in the browser of the phone.
/// </summary>
public static class Links
{
    /// <summary>
    /// Opens <paramref name="url"/>, an absolute <c>https</c> link, in the browser.
    /// </summary>
    public static void Open(string url)
    {
        var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(url));
        intent.AddFlags(ActivityFlags.NewTask);
        global::Android.App.Application.Context.StartActivity(intent);
    }
}
