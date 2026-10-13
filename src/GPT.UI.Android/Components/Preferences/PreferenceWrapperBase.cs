using Android.Content;
using Android.Graphics.Drawables;
using AndroidX.Preference;

namespace GPT.Components.Preferences;

public abstract class PreferenceWrapperBase<TBuilder> : IPreferenceWrapper
    where TBuilder : PreferenceWrapperBase<TBuilder>
{
    protected string? title;
    protected string? summary;
    protected int? icon;

    public TBuilder SetTitle(string? title)
    {
        this.title = title;
        return (TBuilder)this;
    }

    public TBuilder SetSummary(string? summary)
    {
        this.summary = summary;
        return (TBuilder)this;
    }

    public TBuilder SetIcon(int? icon)
    {
        this.icon = icon;
        return (TBuilder)this;
    }

    protected Drawable? GetDrawable(Context context)
    {
        return icon is null ? null : context.Resources!.GetDrawable(icon.Value);
    }

    public abstract Preference Build();

    public abstract void Dispose();
}
