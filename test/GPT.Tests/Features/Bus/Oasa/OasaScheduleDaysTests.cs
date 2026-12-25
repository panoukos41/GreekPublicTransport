using GPT.Features.Bus.Oasa;
using static System.DayOfWeek;

namespace GPT.Tests.Features.Bus.Oasa;

/// <summary>
/// The schedule descriptions as OASA sends them (<c>sdc_descr_eng</c> of <c>getScheduleDaysMasterline</c>),
/// so every pattern seen stays covered. Add a case when OASA sends a new one.
/// </summary>
public sealed class OasaScheduleDaysTests
{
    // Seen in the downloads of 2026-10, all winter schedules.
    [Test]
    [Arguments("WINTER DAILY", new[] { Monday, Tuesday, Wednesday, Thursday, Friday })]
    [Arguments("WINTER SATURDAY", new[] { Saturday })]
    [Arguments("WINTER SUNDAY", new[] { Sunday })]
    [Arguments("WINTER MONDAY", new[] { Monday })]
    [Arguments("WINTER WEDNESDAY", new[] { Wednesday })]
    [Arguments("WINTER FRIDAY", new[] { Friday })]
    [Arguments("WINTER MONDAY TO THURSDAY", new[] { Monday, Tuesday, Wednesday, Thursday })]
    [Arguments("WINTER SATURDAY, SUNDAY", new[] { Saturday, Sunday })]
    [Arguments("WINTER ALL DAYS", new[] { Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday })]
    [Arguments("WINTER ALL DAYS EXCEPT SUNDAY", new[] { Monday, Tuesday, Wednesday, Thursday, Friday, Saturday })]
    [Arguments("WINTER MONDAY,TUESDAY,THURSDAY,FRIDAY", new[] { Monday, Tuesday, Thursday, Friday })]
    [Arguments("WINTER TUESDAY,WEDNESDAY,THURSDAY,FRIDAY", new[] { Tuesday, Wednesday, Thursday, Friday })]
    public async Task Parses_the_patterns_OASA_sends(string description, DayOfWeek[] expected)
    {
        var days = OasaScheduleDays.Parse(description);

        await Assert.That(Text(days)).IsEqualTo(Text(expected));
    }

    // Not seen yet, the same patterns in the other season and in another casing.
    [Test]
    [Arguments("SUMMER DAILY", new[] { Monday, Tuesday, Wednesday, Thursday, Friday })]
    [Arguments("SUMMER SATURDAY, SUNDAY", new[] { Saturday, Sunday })]
    [Arguments("winter monday to thursday", new[] { Monday, Tuesday, Wednesday, Thursday })]
    [Arguments("DAILY", new[] { Monday, Tuesday, Wednesday, Thursday, Friday })]
    public async Task Parses_the_patterns_in_other_forms(string description, DayOfWeek[] expected)
    {
        var days = OasaScheduleDays.Parse(description);

        await Assert.That(Text(days)).IsEqualTo(Text(expected));
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("WINTER")]
    [Arguments("WINTER HOLIDAYS")]
    [Arguments("WINTER SATURDAY, HOLIDAYS")]
    [Arguments("WINTER FRIDAY TO MONDAY")]
    [Arguments("WINTER ALL DAYS EXCEPT HOLIDAYS")]
    [Arguments("WINTER 1, 2")]
    public async Task Gives_no_days_for_an_unknown_pattern(string? description)
    {
        var days = OasaScheduleDays.Parse(description);

        await Assert.That(days.IsEmpty).IsTrue();
    }

    // Compared as text so the order counts and a failure shows both lists.
    private static string Text(IEnumerable<DayOfWeek> days) => string.Join(", ", days);
}
