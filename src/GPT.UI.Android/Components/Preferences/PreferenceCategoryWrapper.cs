using AndroidX.Preference;

namespace GPT.Components.Preferences;

public sealed class PreferenceCategoryWrapper : PreferenceWrapperBase<PreferenceCategoryWrapper>, IPreferenceScreenWrapper
{
    private readonly List<IPreferenceWrapper> builders = new();
    private CompositeDisposable? disposables = new();

    public PreferenceScreen Screen { get; set; }

    public PreferenceCategoryWrapper(PreferenceScreen screen, string? title = null)
    {
        Screen = screen;
        this.title = title;
    }

    public IPreferenceScreenWrapper Add(IPreferenceWrapper preference)
    {
        builders.Add(preference);
        return this;
    }

    public override Preference Build()
    {
        if (disposables is null)
        {
            throw new InvalidOperationException("Object has already been disposed");
        }

        var category = new PreferenceCategory(Screen.Context)
        {
            Title = title,
            IconSpaceReserved = icon is { },
            Icon = GetDrawable(Screen.Context),
            //InitialExpandedChildrenCount = 0,
            Persistent = false,
        };
        Screen.AddPreference(category);

        foreach (var builder in builders)
        {
            builder.DisposeWith(disposables);
            category.AddPreference(builder.Build());
        }
        return category;
    }

    public override void Dispose()
    {
        disposables?.Dispose();
        disposables = null;
    }

    void IPreferenceScreenWrapper.Build()
    {
    }

}
