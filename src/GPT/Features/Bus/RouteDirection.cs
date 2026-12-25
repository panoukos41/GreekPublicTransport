using System.Text.Json.Serialization;

namespace GPT.Features.Bus;

/// <summary>
/// The direction of a <see cref="Route"/> inside its line (OASA RouteType).
/// A line that goes both ways has an inbound route that starts where the outbound one ends,
/// it does not need to use the same stops.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RouteDirection
{
    /// <summary>RouteType 1.</summary>
    Outbound = 1,
    /// <summary>RouteType 2.</summary>
    Inbound = 2,
}
