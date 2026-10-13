using Android.Content;
using AndroidX.Preference;
using ReactiveUI;
using ListPreference = AndroidX.Preference.ListPreference;

namespace GPT.Components.Preferences;

public sealed class ListPreferenceWrapper<T> : PreferenceWrapperBase<ListPreferenceWrapper<T>>, IDisposable where T : notnull
{
    private readonly Dictionary<string, T> values = new();
    private readonly Context context;
    private Func<T, string> keySelector;
    private string selected = string.Empty;
    private Action<T>? onSelected;
    private IDisposable? subscription;

    public ListPreferenceWrapper(Context context, string? title = null, Func<T, string>? keySelector = null)
    {
        this.context = context;
        this.title = title;
        this.keySelector = keySelector ?? (item => item.ToString()!);
        summary = "%1$s";
    }

    public ListPreferenceWrapper<T> Add(T item)
    {
        values[keySelector(item)] = item;
        return this;
    }

    public ListPreferenceWrapper<T> AddMany(IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            values[keySelector(item)] = item;
        }
        return this;
    }

    public ListPreferenceWrapper<T> SetKeySelector(Func<T, string> keySelector)
    {
        this.keySelector = keySelector;
        return this;
    }

    public ListPreferenceWrapper<T> SetSelected(T Item)
    {
        selected = keySelector(Item);
        return this;
    }

    public ListPreferenceWrapper<T> OnSelected(Action<T> action)
    {
        onSelected = action;
        return this;
    }

    public override Preference Build()
    {
        var list = new ListPreference(context)
        {
            Key = Guid.NewGuid().ToString("N"),
            Title = title,
            DialogTitle = title,
            Summary = summary,
            IconSpaceReserved = icon is { },
            Icon = GetDrawable(context),
            Persistent = false,
        };
        var keys = values.Keys.ToArray();

        list.SetEntries(keys);
        list.SetEntryValues(keys);
        if (selected != string.Empty)
        {
            list.SetValueIndex(keys.IndexOf(selected));
        }
        if (onSelected is { })
        {
            subscription = list
                .Events()
                .PreferenceChange
                .Select(args => args.NewValue?.ToString())
                .WhereNotNull()
                .DistinctUntilChanged()
                .Select(key => values[key])
                .Subscribe(onSelected);
        }
        return list;
    }

    public override void Dispose()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
