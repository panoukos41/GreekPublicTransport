namespace GPT.Features.Bus.Oasa;

/// <summary>
/// Reads the days a schedule runs on from its English OASA description, eg: <c>WINTER MONDAY TO THURSDAY</c>.
/// </summary>
/// <remarks>
/// The description is a season and a day pattern. <c>DAILY</c> is Monday to Friday: lines that run on
/// weekends have their own Saturday and Sunday schedules next to it, and <c>ALL DAYS</c> is used for all seven.
/// </remarks>
internal static class OasaScheduleDays
{
    private static readonly DayOfWeek[] Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    private static readonly string[] Seasons = ["WINTER", "SUMMER"];

    /// <summary>
    /// The days in <paramref name="description"/>, Monday first. Empty when it is not a known pattern.
    /// </summary>
    public static ImmutableArray<DayOfWeek> Parse(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return [];

        var text = description.Trim().ToUpperInvariant();
        foreach (var season in Seasons)
        {
            if (text.StartsWith(season, StringComparison.Ordinal)) text = text[season.Length..].Trim();
        }

        const string except = "ALL DAYS EXCEPT ";
        if (text.StartsWith(except, StringComparison.Ordinal))
        {
            var excluded = Parse(text[except.Length..]);
            return excluded.IsEmpty ? [] : [.. Week.Except(excluded)];
        }

        if (text == "ALL DAYS") return [.. Week];
        if (text == "DAILY") return [.. Week[..5]];

        var range = text.Split(" TO ", StringSplitOptions.TrimEntries);
        if (range is [var first, var last] && Day(first) is { } from && Day(last) is { } to)
        {
            int start = Array.IndexOf(Week, from), end = Array.IndexOf(Week, to);
            return start <= end ? [.. Week[start..(end + 1)]] : [];
        }

        var days = text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(Day)
            .ToArray();
        return days.Length > 0 && days.All(static day => day is not null)
            ? [.. Week.Where(day => days.Contains(day))]
            : [];
    }

    private static DayOfWeek? Day(string name) =>
        Enum.TryParse<DayOfWeek>(name, ignoreCase: true, out var day) && !int.TryParse(name, out _) ? day : null;
}
