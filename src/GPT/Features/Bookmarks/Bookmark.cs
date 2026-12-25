using System.Diagnostics;
using System.Text.Json.Serialization;

namespace GPT.Features.Bookmarks;

/// <summary>
/// A page the user keeps, eg: their stop or a line they take.
/// </summary>
[DebuggerDisplay("Id: {Id}, Name: {Name}, Hint: {Hint}")]
public sealed record Bookmark
{
    /// <summary>
    /// Where the page is, a <see cref="Primitives.Location"/> like <c>oasa/stops/240092</c>; one bookmark per page.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// The page of <see cref="Id"/>; none when this version of the app does not know it.
    /// </summary>
    [JsonIgnore]
    public Location? Location => Location.TryParse(Id, out var location) ? location : null;

    /// <summary>
    /// The number of the line or the name of the stop, when it was saved.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The description of the line or the street of the stop, when it was saved.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// The user's own words, eg: where they came from, to tell apart stops with the same name.
    /// </summary>
    public string? Hint { get; init; }

    /// <summary>
    /// The place in the list of bookmarks, the user can change it.
    /// </summary>
    public int Order { get; init; }
}
