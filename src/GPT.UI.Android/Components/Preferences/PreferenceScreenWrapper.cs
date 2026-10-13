using AndroidX.Preference;

namespace GPT.Components.Preferences;

public sealed class PreferenceScreenWrapper : IPreferenceScreenWrapper, IDisposable
{
    private readonly List<IPreferenceWrapper> builders = new();
    private CompositeDisposable? disposables = new();

    public PreferenceScreen Screen { get; }

    public PreferenceScreenWrapper(PreferenceScreen screen)
    {
        Screen = screen;
    }

    public IPreferenceScreenWrapper Add(IPreferenceWrapper builder)
    {
        builders.Add(builder);
        return this;
    }

    public void Build()
    {
        if (disposables is null)
        {
            throw new InvalidOperationException("Object has already been disposed");
        }

        foreach (var builder in builders)
        {
            builder.DisposeWith(disposables);
            Screen.AddPreference(builder.Build());
        }
    }

    public void Dispose()
    {
        disposables?.Dispose();
        disposables = null;
    }
}
