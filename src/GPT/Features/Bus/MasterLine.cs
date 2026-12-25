using System.Diagnostics;

namespace GPT.Features.Bus;

/// <summary>
/// The bus line a passenger knows by its number eg: 021, grouping
/// the <see cref="Line"/> objects (variants) that belong to it.
/// </summary>
[DebuggerDisplay("Id: {Id}, Name: {Name}, Lines: {Lines.Length}")]
public sealed record MasterLine
{
    /// <summary>
    /// The unique id (ml_code), the <see cref="Line.MasterLineCode"/> of its lines.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The number of the line eg: 021, or a combined one eg: 025-026
    /// </summary>
    public required string Name { get; init; }

    public required Description Description { get; init; }

    /// <summary>
    /// The code of the schedule the master line follows.
    /// </summary>
    public string? SdcCode { get; init; }

    /// <summary>
    /// The is_complex value from OASA, its meaning is not documented.
    /// </summary>
    public string? IsComplex { get; init; }

    /// <summary>
    /// The lines that belong to this master line.
    /// </summary>
    public Line[] Lines { get; init; } = [];
}
