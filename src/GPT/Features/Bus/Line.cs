using System.Diagnostics;

namespace GPT.Features.Bus;

/// <summary>
/// Bus line object containing info for a line.
/// </summary>
[DebuggerDisplay("Id: {Id}, Name: {Name}")]
public sealed record Line
{
    /// <summary>
    /// The unique id.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The name of the line eg: 214
    /// </summary>
    public required string Name { get; init; }

    public required Description Description { get; init; }

    /// <summary>
    /// The code of the master line this line belongs to. Lines of the same master line
    /// are variants of each other eg: the two directions of a circular line.
    /// </summary>
    public string? MasterLineCode { get; init; }

    /// <summary>
    /// The code of the schedule the line follows.
    /// </summary>
    public string? SdcCode { get; init; }

    /// <summary>
    /// What the line covers of its master line, taken from the description.
    /// </summary>
    public LineVariant Variant { get; init; }

    /// <summary>
    /// The mld_master value from OASA, it does not mark one line per master line.
    /// </summary>
    public bool IsMaster { get; init; }

    public string[] RouteIds { get; set; } = [];

    public string[] SchedulelIds { get; set; } = [];
}
