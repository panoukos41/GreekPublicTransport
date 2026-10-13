using Android.Content.PM;
using Android.Runtime;
using AndroidX.Preference;
using GPT.App;
using GPT.Bus;
using GPT.Common;
using Semver;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace GPT.UI.Android;

[Application]
public sealed class AndroidApp : Application
{
    public AndroidApp(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
    {
    }

    public override void OnCreate()
    {
        base.OnCreate();
        Services.Initialize(new AndroidServiceProvider());

        var settings = Services.Resolve<IPreferencesProvider>();
        var version = settings.Version;

        UpdateTheme();
    }

    public static void UpdateTheme()
    {
        var preferences = Services.Resolve<IPreferencesProvider>();
        var manager = UiModeManager.FromContext(Context);
        manager!.NightMode = preferences.Theme.Name switch
        {
            nameof(GPT.Common.Theme.Dark) => UiNightMode.Yes,
            nameof(GPT.Common.Theme.Light) => UiNightMode.No,
            _ => UiNightMode.Auto
        };
    }
}

public sealed class AndroidServiceProvider : ServiceProvider
{
    protected override string DatabaseDirectory { get; } =
        Application.Context.GetExternalFilesDir(null)!.AbsolutePath;

    protected override INavigationHost GetNavigationHost()
    {
        return new NavigationHost()
            .Map("oasa", () => new LineCollectionView())
            .Map("oasa/line/{}", () => new LineDetailsView())
            .Map("oasa/stop/{}", () => new StopDetailsView())
            .Map("settings", () => new PreferencesView());
    }

    protected override IPreferencesProvider GetSettings()
    {
        return new AndroidPreferencesProvider();
    }
}

public sealed class AndroidPreferencesProvider : IPreferencesProvider
{
    private readonly object locker = new();

    public string? LandingPage
    {
        get => GetValue<string>();
        set => SetValue(value);
    }

    public Language Language
    {
        get => GetValue<Language>() ?? Language.English;
        set => SetValue(value);
    }

    public Theme Theme
    {
        get => GetValue<Theme>() ?? Theme.System;
        set => SetValue(value);
    }

    public SemVersion Version
    {
        get
        {
            var packageName = Application.Context.PackageName!;
            //var packageInfo = Application.Context.PackageManager!.GetPackageInfo(packageName, PackageManager.PackageInfoFlags.Of(128));
#pragma warning disable CS0618 // Type or member is obsolete, use above when ready
            var packageInfo = Application.Context.PackageManager!.GetPackageInfo(packageName, PackageInfoFlags.MetaData)!;
#pragma warning restore CS0618 // Type or member is obsolete

            var ver = packageInfo.VersionName;
            var num = packageInfo.VersionCode;

            return SemVersion.Parse(ver, SemVersionStyles.Strict);
        }
    }

    public void Reset()
    {
        LandingPage = null;
        Language = null!;
        Theme = null!;
    }

    private T? GetValue<T>([CallerMemberName] string? callerName = null)
    {
        lock (locker)
        {
            using var preferences = PreferenceManager.GetDefaultSharedPreferences(Application.Context)!;
            var preference = preferences.GetString(callerName, null);

            return string.IsNullOrWhiteSpace(preference) ? default : JsonSerializer.Deserialize<T>(preference, Options.Json);
        }
    }

    private void SetValue<T>(T? value, [CallerMemberName] string? callerName = null)
    {
        lock (locker)
        {
            using var preferences = PreferenceManager.GetDefaultSharedPreferences(Application.Context)!;
            var editor = preferences.Edit()!;

            if (value is null)
            {
                editor.Remove(callerName);
            }
            else
            {
                var json = JsonSerializer.Serialize(value, Options.Json);
                editor.PutString(callerName, json);
            }
            editor.Apply();
        }
    }
}
