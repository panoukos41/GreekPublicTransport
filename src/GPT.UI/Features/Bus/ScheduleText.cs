using GPT.Features.Bus;
using System.Globalization;

namespace GPT.UI.Features.Bus;

/// <summary>
/// The days of a schedule as text, in the language of the device.
/// </summary>
public static class ScheduleText
{
    /// <summary>
    /// <c>Every day</c>, a range (<c>Mon - Fri</c>), one day (<c>Saturday</c>) or the days (<c>Mon, Tue, Thu</c>).
    /// The description of the schedule when its days are not known.
    /// </summary>
    public static string Days(Schedule schedule)
    {
        var days = schedule.Days;
        if (days.IsEmpty) return schedule.Description.ToString();
        if (days.Length == 7) return "Every day";

        var names = CultureInfo.CurrentCulture.DateTimeFormat;
        if (days.Length == 1) return names.GetDayName(days[0]);

        var indexes = days.Select(DayIndex).ToArray();
        var consecutive = indexes.Zip(indexes.Skip(1)).All(static pair => pair.Second == pair.First + 1);
        return consecutive && days.Length > 2
            ? $"{names.GetAbbreviatedDayName(days[0])} - {names.GetAbbreviatedDayName(days[^1])}"
            : string.Join(", ", days.Select(names.GetAbbreviatedDayName));
    }

    /// <summary>
    /// The place of <paramref name="day"/> in a week that starts on Monday.
    /// </summary>
    public static int DayIndex(DayOfWeek day) => ((int)day + 6) % 7;
}
