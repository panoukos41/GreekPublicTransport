using GPT.Primitives;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GPT.Common.Serialization;

/// <summary>
/// Reads/writes <see cref="GeoLocation"/> as a GeoJSON <c>Point</c>:
/// <c>{ "type": "Point", "coordinates": [longitude, latitude] }</c>.
/// </summary>
public sealed class GeoLocationJsonConverter : JsonConverter<GeoLocation>
{
    public override GeoLocation Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var coordinates = document.RootElement.GetProperty("coordinates");
        var longitude = coordinates[0].GetDouble();
        var latitude = coordinates[1].GetDouble();

        return new GeoLocation(longitude: longitude, latitude: latitude);
    }

    public override void Write(Utf8JsonWriter writer, GeoLocation value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("type", "Point");
        writer.WriteStartArray("coordinates");
        writer.WriteNumberValue(value.Longitude);
        writer.WriteNumberValue(value.Latitude);
        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}
