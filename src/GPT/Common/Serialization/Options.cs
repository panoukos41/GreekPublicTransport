using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace GPT.Common.Serialization;

public static class Options
{
    public static JsonSerializerOptions Json { get; } = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = null,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.GreekandCoptic),
        Converters = { new NumberAsStringJsonConverter() },
    };
}
