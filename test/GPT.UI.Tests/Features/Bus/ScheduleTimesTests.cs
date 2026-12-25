using GPT.Features.Bus;
using GPT.UI.Features.Bus;
using static System.DayOfWeek;

namespace GPT.UI.Tests.Features.Bus;

/// <summary>
/// The next trip of a line: today's, else the first of tomorrow, with the schedule that runs on each day.
/// </summary>
public sealed class ScheduleTimesTests
{
    private static readonly TimeSpan Athens = TimeSpan.FromHours(2);

    // Weekdays 06:00, 12:00, 23:30 and 24:40 (00:40 of the next day); Saturday from 08:00.
    private static readonly Schedule[] Schedules =
    [
        Schedule("weekdays", [Monday, Tuesday, Wednesday, Thursday, Friday], "06:00", "12:00", "23:30", "1.00:40:00"),
        Schedule("saturday", [Saturday], "08:00", "20:00"),
    ];

    [Test]
    [Arguments("2026-10-28 05:00", "2026-10-28 06:00")] // Wednesday, before the first trip
    [Arguments("2026-10-28 12:00", "2026-10-28 12:00")] // a trip leaving now is still the next
    [Arguments("2026-10-28 12:01", "2026-10-28 23:30")]
    [Arguments("2026-10-28 23:45", "2026-10-29 00:40")] // the trip past midnight of the same service day
    [Arguments("2026-10-29 00:30", "2026-10-29 00:40")] // after midnight, yesterday's late trip
    [Arguments("2026-10-29 00:50", "2026-10-29 06:00")] // after it, the first of the new day
    [Arguments("2026-10-30 23:45", "2026-10-31 00:40")] // Friday night, its late trip
    [Arguments("2026-10-31 01:00", "2026-10-31 08:00")] // Saturday uses its own schedule
    public async Task Finds_the_next_trip(string now, string expected)
    {
        var next = ScheduleTimes.NextDeparture(Schedules, static schedule => schedule.Go, At(now));

        await Assert.That(next?.At).IsEqualTo(At(expected));
    }

    // Only today and tomorrow are looked at: Saturday after its last trip, Sunday has no schedule.
    [Test]
    public async Task No_trip_today_or_tomorrow_is_none()
    {
        var next = ScheduleTimes.NextDeparture(Schedules, static schedule => schedule.Go, At("2026-10-31 21:00"));

        await Assert.That(next).IsNull();
    }

    [Test]
    public async Task Tomorrow_is_after_today()
    {
        var evening = ScheduleTimes.NextDeparture(Schedules, static schedule => schedule.Go, At("2026-10-28 23:45"));
        var morning = ScheduleTimes.NextDeparture(Schedules, static schedule => schedule.Go, At("2026-10-29 00:50"));

        await Assert.That(evening!.Value.At < morning!.Value.At).IsTrue();
    }

    [Test]
    public async Task No_schedules_is_no_trip()
    {
        var next = ScheduleTimes.NextDeparture([], static schedule => schedule.Go, At("2026-10-28 12:00"));

        await Assert.That(next).IsNull();
    }

    private static DateTimeOffset At(string text) =>
        new(DateTime.ParseExact(text, "yyyy-MM-dd HH:mm", null), Athens);

    private static Schedule Schedule(string id, DayOfWeek[] days, params string[] starts) => new()
    {
        Id = id,
        LineId = "1",
        Name = "1",
        SdcCode = id,
        Description = new() { English = id },
        Days = [.. days],
        Go = [.. starts.Select((start, index) => new ScheduleEntry
        {
            Order = index,
            First = new ScheduleLeg { Start = TimeSpan.Parse(start), End = TimeSpan.Parse(start) },
        })],
    };
}
