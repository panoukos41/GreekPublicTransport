using Ardalis.SmartEnum;
using Ardalis.SmartEnum.SystemTextJson;
using GPT.App;
using Semver;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace GPT.Common;

public interface IPreferencesProvider
{
    string? LandingPage { get; set; }

    Language Language { get; set; }

    Theme Theme { get; set; }

    SemVersion Version { get; }

    void Reset();
}

[JsonConverter(typeof(SmartEnumNameConverter<Theme, int>))]
public sealed class Theme : SmartEnum<Theme, int>
{
    public static readonly Theme System = new(0);
    public static readonly Theme Light = new(1);
    public static readonly Theme Dark = new(2);

    private Theme(int value, [CallerMemberName] string? name = null) : base(name, value)
    {
    }
}
