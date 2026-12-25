using System.Diagnostics;

namespace GPT.Features.Bus;

[DebuggerDisplay("Id: {Id}, Description: {Description}")]
public sealed record Schedule
{
    /// <summary>
    /// The unique id.
    /// </summary>
    public required string Id { get; init; }

    public required Description Description { get; init; }

    /// <summary>
    /// The id of the <see cref="Line"/> this schedule belongs to.
    /// </summary>
    public required string LineId { get; init; }

    /// <summary>
    /// The name of the line eg: 214
    /// </summary>
    public required string Name { get; init; }

    public required string SdcCode { get; init; }

    /// <summary>
    /// The days the schedule runs on, Monday first. Empty when they are not known.
    /// </summary>
    public ImmutableArray<DayOfWeek> Days { get; init; } = [];

    /// <summary>
    /// The trips OASA lists for the starting point.
    /// </summary>
    public ScheduleEntry[] Go { get; init; } = [];

    /// <summary>
    /// The trips OASA lists for the terminal point.
    /// </summary>
    public ScheduleEntry[] Come { get; init; } = [];

    /// <summary>
    /// Creates the id of a schedule from the line id, the line name and the sdc code.
    /// </summary>
    public static string CreateId(string lineId, string name, string sdcCode) => $"{name}.{lineId}.{sdcCode}";
}

/// <summary>
/// One vehicle trip of a <see cref="Schedule"/>, made of up to two legs.
/// </summary>
public sealed record ScheduleEntry
{
    /// <summary>
    /// The position of the trip in the day.
    /// </summary>
    public required int Order { get; init; }

    public ScheduleLeg? First { get; init; }

    public ScheduleLeg? Second { get; init; }
}

/// <summary>
/// A part of a trip. Times are counted from the start of the service day
/// so a trip after midnight is more than 24 hours.
/// </summary>
public sealed record ScheduleLeg
{
    /// <summary>
    /// The line the leg runs on, null when the vehicle is just moving between terminals.
    /// </summary>
    public string? LineId { get; init; }

    public required TimeSpan Start { get; init; }

    public required TimeSpan End { get; init; }

    public string? Note { get; init; }
}
