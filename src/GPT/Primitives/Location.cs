using System.Diagnostics.CodeAnalysis;

namespace GPT.Primitives;

/// <summary>
/// Where a page of the app is, written as a path: <c>oasa/lines</c>, <c>oasa/lines/021</c>, <c>oasa/stops/240092</c>, <c>settings</c>.
/// </summary>
public abstract record Location
{
    private protected Location()
    {
    }

    /// <summary>
    /// The location written in <paramref name="value"/>.
    /// </summary>
    /// <exception cref="FormatException"><paramref name="value"/> is not a location.</exception>
    public static Location Parse(string value) =>
        TryParse(value, out var location) ? location : throw new FormatException($"'{value}' is not a location.");

    /// <summary>
    /// The location written in <paramref name="value"/>; false when it is not one.
    /// </summary>
    public static bool TryParse([NotNullWhen(true)] string? value, [NotNullWhen(true)] out Location? location)
    {
        location = value?.Split('/') switch
        {
            [Oasa.Segment, .. var rest] => Oasa.From(rest),
            [Settings.Segment] => Settings.Value,
            _ => null,
        };
        return location is not null;
    }

    /// <summary>
    /// The path of the location, which <see cref="Parse"/> reads.
    /// </summary>
    public abstract override string ToString();

    /// <summary>
    /// A page of the OASA buses.
    /// </summary>
    public abstract record Oasa : Location
    {
        internal const string Segment = "oasa";

        private protected Oasa()
        {
        }

        internal static Oasa? From(string[] segments) => segments switch
        {
            ["lines"] => new Lines(),
            ["lines", { Length: > 0 } id] => new Lines(id),
            ["stops", { Length: > 0 } id] => new Stops(id),
            _ => null,
        };

        /// <summary>
        /// The lines, or with an <paramref name="Id"/> one master line.
        /// </summary>
        public sealed record Lines(string? Id = null) : Oasa
        {
            /// <inheritdoc/>
            public override string ToString() => Id is null ? $"{Segment}/lines" : $"{Segment}/lines/{Id}";
        }

        /// <summary>
        /// A stop.
        /// </summary>
        public sealed record Stops(string Id) : Oasa
        {
            /// <inheritdoc/>
            public override string ToString() => $"{Segment}/stops/{Id}";
        }
    }

    /// <summary>
    /// The settings of the app.
    /// </summary>
    public sealed record Settings : Location
    {
        internal const string Segment = "settings";

        private Settings()
        {
        }

        public static Settings Value { get; } = new();

        /// <inheritdoc/>
        public override string ToString() => Segment;
    }
}
