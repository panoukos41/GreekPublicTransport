namespace GPT.Features.Bus.Oasa;

/// <summary>
/// How long the <see cref="OasaBusProvider"/> trusts what it cached.
/// </summary>
public sealed record OasaCacheOptions
{
    /// <summary>
    /// After this the data is loaded from OASA again (the stale copy is still used when OASA can not be reached).
    /// Lines, routes, stops and timetables change rarely. Defaults to 7 days.
    /// </summary>
    public TimeSpan TimeToLive { get; init; } = TimeSpan.FromDays(7);
}
