using GPT.Features.Bus;

namespace GPT.UI.Features.Bus;

/// <summary>
/// Which schedule runs today and which of its trips leaves next.
/// </summary>
public static class ScheduleTimes
{
    /// <summary>
    /// The schedule that runs on <paramref name="day"/>, the one with fewest days when more do (Friday before
    /// Monday to Friday). Null when none runs on that day.
    /// </summary>
    public static Schedule? RunningOn(IEnumerable<Schedule> schedules, DayOfWeek day) => schedules
        .Where(schedule => schedule.Days.Contains(day))
        .MinBy(static schedule => schedule.Days.Length);

    /// <summary>
    /// The legs that start the trips (the first leg of a trip is when it leaves), earliest first.
    /// </summary>
    public static ScheduleLeg[] Departures(IEnumerable<ScheduleEntry> entries) =>
    [
        .. entries
            .Select(static entry => entry.First ?? entry.Second)
            .OfType<ScheduleLeg>()
            .OrderBy(static leg => leg.Start),
    ];

    /// <summary>
    /// The place in <paramref name="legs"/> (earliest first) of the next trip from <paramref name="now"/>, -1
    /// when the last trip of the day has left.
    /// </summary>
    public static int Next(ScheduleLeg[] legs, TimeSpan now)
    {
        // After midnight a trip of the service day before is over 24 hours.
        var day = TimeSpan.FromHours(24);
        var target = now < TimeSpan.FromHours(6) && legs.Any(leg => leg.Start >= day) ? now + day : now;
        return Array.FindIndex(legs, leg => leg.Start >= target);
    }

    /// <summary>
    /// The next trip at or after <paramref name="now"/>, and when it leaves: today's, else the first of tomorrow.
    /// </summary>
    /// <remarks>
    /// Each service day uses the schedule that runs on it (a Sunday is not a Saturday), and a trip after midnight
    /// belongs to the day before (over 24 hours), so yesterday's late trips are looked at too.
    /// </remarks>
    /// <param name="trips">The trips of a schedule to use, eg: <c>schedule => schedule.Go</c>.</param>
    public static (ScheduleLeg Leg, DateTimeOffset At)? NextDeparture(IReadOnlyCollection<Schedule> schedules, Func<Schedule, ScheduleEntry[]> trips, DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.Date, now.Offset);
        for (var day = -1; day <= 1; day++)
        {
            var start = today.AddDays(day);
            if (RunningOn(schedules, start.DayOfWeek) is not { } schedule) continue;

            foreach (var leg in Departures(trips(schedule)))
            {
                var at = start + leg.Start;
                if (at >= now) return (leg, at);
            }
        }
        return null;
    }

    /// <summary>
    /// The time of day of a leg, eg: <c>07:40</c>. Times past midnight are over 24 hours.
    /// </summary>
    public static string Text(ScheduleLeg leg) => new TimeSpan(leg.Start.Ticks % TimeSpan.TicksPerDay).ToString(@"hh\:mm");
}
