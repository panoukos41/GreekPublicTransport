using Android.Content;
using AndroidX.Preference;

namespace GPT.Components.Preferences;

public sealed class PreferenceInfoWrapper : PreferenceWrapperBase<PreferenceInfoWrapper>, IPreferenceWrapper, IDisposable
{
    private readonly Context context;
    private Action? onClick;
    private IDisposable? subscription;

    public PreferenceInfoWrapper(Context context, string? title, string? summary, int? icon = null, Action? onClick = null)
    {
        this.context = context;
        this.title = title;
        this.summary = summary;
        this.icon = icon;
        this.onClick = onClick;
    }

    public PreferenceInfoWrapper OnClick(Action action)
    {
        onClick = action;
        return this;
    }

    public override Preference Build()
    {
        var preference = new Preference(context)
        {
            Key = Guid.NewGuid().ToString("N"),
            Title = title,
            Summary = summary,
            IconSpaceReserved = icon is { },
            Icon = GetDrawable(context),
            Persistent = false,
        };
        if (onClick is { })
        {
            subscription = preference
                .Events()
                .PreferenceClick
                .Subscribe(_ => onClick());
        }
        return preference;
    }

    public override void Dispose()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
