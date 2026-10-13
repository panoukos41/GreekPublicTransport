using GPT.Abstractions;
using GPT.Common;
using GPT.Components.Preferences;
using GPT.UI.Android;
using Theme = GPT.Common.Theme;

namespace GPT.App;

public sealed class Vm : IViewModelTitle
{
    public IObservable<string?> Title { get; } = Observable.Return("Settings");
}

public sealed class PreferencesView : PreferenceFragmentBase<Vm>, IViewNoBottomBar
{
    private readonly IPreferencesProvider provider;

    public PreferencesView() : base(false)
    {
        ViewModel = new Vm();
        provider = Services.Resolve<IPreferencesProvider>();
    }

    public override void CreatePreferences(IPreferenceScreenWrapper preferenceScreen)
    {
        preferenceScreen
            .AddCategory(category => category
                .SetTitle("General")
                .AddList<Theme>(list => list
                    .SetTitle(nameof(Theme))
                    .AddMany(Theme.List)
                    .SetKeySelector(theme => theme.Name)
                    .SetSelected(provider.Theme)
                    .OnSelected(theme =>
                    {
                        provider.Theme = theme;
                        AndroidApp.UpdateTheme();
                    })
                )
                .AddList<Language>(list => list
                    .SetTitle(nameof(Language))
                    .AddMany(Language.List)
                    .SetKeySelector(lang => lang.Name)
                    .SetSelected(provider.Language)
                    .OnSelected(lang =>
                    {
                        provider.Language = lang;
                        Language.Current = lang;
                    })
                )
            )
            .AddCategory(category => category
                .SetTitle("Application")
                .AddEditText(edit => edit
                    .SetTitle("Landing Page")
                    .SetDefault("oasa")
                    .SetSummary(provider.LandingPage)
                    .OnChange(landingPage => provider.LandingPage = landingPage)
                )
            )
            .AddCategory(category => category
                .SetTitle("About")
                .AddInfo(info => info
                    .SetTitle("Version")
                    .SetSummary(provider.Version.ToString())
                )
                .AddInfo(info => info
                    .SetTitle("Releases")
                    .SetSummary("Bluh bluh...")
                    .OnClick(() => { })
                )
                .AddInfo(info => info
                    .SetTitle("Description")
                    .SetSummary("Bluh bluh...")
                    .OnClick(() => { })
                )
            );
    }
}
