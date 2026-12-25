using System.Diagnostics;

namespace GPT.Features.Bus;

/// <summary>
/// Information about a bus stop.
/// </summary>
[DebuggerDisplay("Id: {Id}, Description: {Description}")]
public sealed record Stop
{
    /// <summary>
    /// The unique id.
    /// </summary>
    public required string Id { get; init; }

    public required Description Description { get; init; }

    /// <summary>
    /// Where the stop is, none when OASA sent coordinates out of range.
    /// </summary>
    public GeoLocation? Location { get; init; }

    public string[] RouteIds { get; set; } = [];

    /// <summary>
    /// The number shown on the stop sign, it can differ from the <see cref="Id"/>.
    /// </summary>
    public string? PublicId { get; init; }

    public string? Street { get; init; }

    /// <summary>
    /// The direction the stop faces in degrees, null when unknown.
    /// </summary>
    public int? Heading { get; init; }

    public bool IsAmea { get; init; }
}

/// <summary>
/// Arrival information for a route at a bus stop.
/// </summary>
[DebuggerDisplay("Id: {RouteId}")]
public sealed record RouteArrival
{
    public required string RouteId { get; init; }

    public required int[] Minutes { get; init; }
}
