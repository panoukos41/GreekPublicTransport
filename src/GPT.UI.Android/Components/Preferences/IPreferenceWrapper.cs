using AndroidX.Preference;

namespace GPT.Components.Preferences;

public interface IPreferenceWrapper : IDisposable
{
    Preference Build();
}

public interface IPreferenceScreenWrapper : IDisposable
{
    PreferenceScreen Screen { get; }

    IPreferenceScreenWrapper Add(IPreferenceWrapper builder);

    void Build();
}

//new SwitchPreferenceCompat
//new DropDownPreference
//new SeekBarPreference
//new DialogPreference
//new MultiSelectListPreferenceDialogFragmentCompat

public static class IPreferencesBuilderExtensions
{
    public static IPreferenceScreenWrapper Wrap(this PreferenceScreen screen)
    {
        return new PreferenceScreenWrapper(screen);
    }

    public static IPreferenceScreenWrapper AddCategory(this IPreferenceScreenWrapper preferences, Action<PreferenceCategoryWrapper> builder)
    {
        var category = new PreferenceCategoryWrapper(preferences.Screen, null);
        builder(category);
        preferences.Add(category);
        return preferences;
    }

    public static IPreferenceScreenWrapper AddList<T>(this IPreferenceScreenWrapper preferences, Action<ListPreferenceWrapper<T>> builder)
        where T : notnull
    {
        var list = new ListPreferenceWrapper<T>(preferences.Screen.Context);
        builder(list);
        preferences.Add(list);
        return preferences;
    }

    public static IPreferenceScreenWrapper AddEditText(this IPreferenceScreenWrapper preferences, Action<EditTextPreferenceWrapper> builder)
    {
        var editText = new EditTextPreferenceWrapper(preferences.Screen.Context, null);
        builder(editText);
        preferences.Add(editText);
        return preferences;
    }

    public static IPreferenceScreenWrapper AddInfo(this IPreferenceScreenWrapper preferences, Action<PreferenceInfoWrapper> builder)
    {
        var info = new PreferenceInfoWrapper(preferences.Screen.Context, null, null);
        builder(info);
        preferences.Add(info);
        return preferences;
    }
}
