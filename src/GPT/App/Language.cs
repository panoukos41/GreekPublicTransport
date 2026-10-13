using Ardalis.SmartEnum;
using Ardalis.SmartEnum.SystemTextJson;
using System.Globalization;
using System.Reactive.Subjects;
using System.Text.Json.Serialization;

namespace GPT.App;

[JsonConverter(typeof(SmartEnumValueConverter<Language, string>))]
public class Language : SmartEnum<Language, string>
{
    public static readonly Language English = new("English", "en-US");
    public static readonly Language Greek = new("Ελληνικά", "el-GR");

    private Language(string name, string value) : base(name, value)
    {
    }

    private static readonly Subject<Language> _changes = new();
    private static Language _current = null!;

    public static Language Current
    {
        get => _current ??= TryFromValue(CultureInfo.CurrentUICulture.Name, out var lang) ? lang : English;
        set
        {
            _current = value;
            var cult = new CultureInfo(value.Value);
            CultureInfo.DefaultThreadCurrentCulture = cult;
            CultureInfo.DefaultThreadCurrentUICulture = cult;
            _changes.OnNext(_current);
        }
    }

    /// <summary>
    /// Event for when the current language is changed.
    /// </summary>
    public static IObservable<Language> Changed => _changes;
}
