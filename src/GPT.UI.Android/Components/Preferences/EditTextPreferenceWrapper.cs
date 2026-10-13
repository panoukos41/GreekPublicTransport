using Android.Content;
using AndroidX.Preference;
using ReactiveUI;

namespace GPT.Components.Preferences;

public sealed class EditTextPreferenceWrapper : PreferenceWrapperBase<EditTextPreferenceWrapper>, IDisposable
{
    private readonly Context context;
    private Action<string>? onChage;
    private IDisposable? subscription;
    private string? defaultValue;

    public EditTextPreferenceWrapper(Context context, string? title, int? icon = null, Action<string>? onChage = null)
    {
        this.context = context;
        this.title = title;
        this.icon = icon;
        this.onChage = onChage;
    }

    public EditTextPreferenceWrapper SetDefault(string defaultValue)
    {
        this.defaultValue = defaultValue;
        return this;
    }

    public EditTextPreferenceWrapper OnChange(Action<string> action)
    {
        onChage = action;
        return this;
    }

    public override Preference Build()
    {
        var preference = new EditTextPreference(context)
        {
            Key = Guid.NewGuid().ToString("N"),
            Title = title,
            DialogTitle = title,
            Summary = summary ?? defaultValue,
            IconSpaceReserved = icon is { },
            Icon = GetDrawable(context),
            Persistent = false,
        };
        preference.SetDefaultValue(defaultValue);
        if (onChage is { })
        {
            subscription = preference
                .Events()
                .PreferenceChange
                .Select(x => x.NewValue?.ToString())
                .WhereNotNull()
                .Do(x => preference.Summary = x)
                .Subscribe(onChage);
        }
        return preference;
    }

    public override void Dispose()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
