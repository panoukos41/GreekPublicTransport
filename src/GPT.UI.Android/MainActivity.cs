using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Window;
using Goo.Android;
using GPT.UI.Android.Common;
using GPT.UI.Android.Shell;
using Microsoft.Extensions.Hosting;

namespace GPT.UI.Android;

[Activity(
    Label = "Greek Public Transport",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Density | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : GooActivity
{
    // One host for the process: the activity is created again on some changes, the services stay.
    private static IHost? s_host;
    private const string PagesKey = "pages";

    private ShellCell? _shell;
    private BackCallback? _back;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // The back of the phone (the manifest opts in to this callback, so it never reaches Goo as a key): it closes
        // a sheet or the page shown, and on the root page it leaves the app as Android does.
        _back = new BackCallback(() =>
        {
            if (_shell?.Back() != true) MoveTaskToBack(true);
        });
        OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(IOnBackInvokedDispatcher.PriorityDefault, _back);
    }

    // The page shown pauses while the app is not on screen.
    protected override void OnStart()
    {
        base.OnStart();
        _shell?.Navigator.Start();
    }

    protected override void OnStop()
    {
        _shell?.Navigator.Pause();
        base.OnStop();
    }

    protected override void OnDestroy()
    {
        if (_back is not null) OnBackInvokedDispatcher.UnregisterOnBackInvokedCallback(_back);
        base.OnDestroy();
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        if (_shell is not null) outState.PutStringArray(PagesKey, _shell.Navigator.Save());
        base.OnSaveInstanceState(outState);
    }

    protected override Goo.Window CreateWindow()
    {
        s_host ??= StartHost(FilesDir!.AbsolutePath);
        _shell = new ShellCell(s_host.Services);
        // Android creates the activity again on some changes (eg: dark mode) and after it stopped the app in the
        // background: the pages open then are opened again.
        if (SavedInstanceState?.GetStringArray(PagesKey) is { } pages) _shell.Navigator.Restore(pages);

        return new Goo.Window
        {
            Title = "GPT",
            Theme = AppTheme.Create(),
            Root = _shell,
        };
    }

    private static IHost StartHost(string databaseDirectory)
    {
        var host = GptApp.CreateHostBuilder(databaseDirectory).Build();
        host.Start();
        return host;
    }

    private sealed class BackCallback(Action onBack) : Java.Lang.Object, IOnBackInvokedCallback
    {
        public void OnBackInvoked() => onBack();
    }
}
