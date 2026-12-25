using GPT.Common.Serialization;
using System.Globalization;
using System.Text.Json.Serialization;

namespace GPT.Primitives;

/// <summary>
/// A geographic coordinate.
/// </summary>
/// <remarks>
/// Serializes to/from a GeoJSON <c>Point</c> (<c>{ "type": "Point", "coordinates": [longitude, latitude] }</c>).
/// </remarks>
[JsonConverter(typeof(GeoLocationJsonConverter))]
public readonly record struct GeoLocation
{
    internal GeoLocation(double longitude, double latitude)
    {
        Longitude = longitude;
        Latitude = latitude;
    }

    /// <summary>
    /// Degrees east (positive) or west (negative) of the prime meridian, in [-180, 180].
    /// </summary>
    public double Longitude { get; }

    /// <summary>
    /// Degrees north (positive) or south (negative) of the equator, in [-90, 90].
    /// </summary>
    public double Latitude { get; }

    /// <summary>
    /// The location at <paramref name="longitude"/> and <paramref name="latitude"/>; false when either is out of range.
    /// </summary>
    public static bool TryCreate(double longitude, double latitude, out GeoLocation location)
    {
        var valid = longitude is >= -180 and <= 180 && latitude is >= -90 and <= 90;
        location = valid ? new(longitude, latitude) : default;
        return valid;
    }

    /// <summary>
    /// Returns <c>[longitude, latitude]</c>, matching GeoJSON's <c>coordinates</c> array order.
    /// </summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"[{Longitude}, {Latitude}]");
}
