using System.Diagnostics;

namespace GPT.Features.Bus;

/// <summary>
/// A route represents a list of <see cref="Stop"/> objects,
/// and a description describing the start and the end of it.
/// </summary>
/// <remarks>
/// Routes come and go (temporary detours, market days) so the <see cref="Id"/> is not
/// safe to bookmark. Use the line id and the <see cref="Direction"/> instead.
/// </remarks>
[DebuggerDisplay("Id: {Id}, Name: {Name}, Description: {Description}")]
public sealed record Route
{
    /// <summary>
    /// The unique id.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The name of the line eg: 214
    /// </summary>
    public required string? Name { get; init; }

    public required Description Description { get; init; }

    public string LineId { get; init; } = string.Empty;

    /// <summary>
    /// The direction of the route inside its line, null when OASA sends an unknown type.
    /// </summary>
    public RouteDirection? Direction { get; init; }

    /// <summary>
    /// The length of the route in meters.
    /// </summary>
    public double Distance { get; init; }

    /// <summary>
    /// The ids of the stops of the route, in the order the route visits them.
    /// A stop can appear twice when the route passes it twice.
    /// </summary>
    public string[] StopIds { get; set; } = [];
}
