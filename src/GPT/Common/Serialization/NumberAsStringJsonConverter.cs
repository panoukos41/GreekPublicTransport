using System.Buffers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GPT.Common.Serialization;

/// <summary>
/// Reads a text from a JSON string or number, a number as it is written (eg: <c>5751</c> is <c>"5751"</c>), and
/// writes it as a string.
/// </summary>
/// <remarks>
/// OASA sent its codes as strings and, since December 2026, as numbers.
/// </remarks>
public sealed class NumberAsStringJsonConverter : JsonConverter<string>
{
    public override bool HandleNull => false;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? Encoding.UTF8.GetString(reader.HasValueSequence ? reader.ValueSequence.ToArray() : reader.ValueSpan)
            : reader.GetString();

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
