namespace GPT.Features.Bus.Oasa;

/// <summary>
/// The keys of the sets the <see cref="OasaBusProvider"/> caches, to reset one with <see cref="OasaBusProvider.Reset"/>.
/// </summary>
public static class OasaCacheKeys
{
    /// <summary>
    /// All the master lines, with their lines.
    /// </summary>
    public const string MasterLines = "masterlines";

    public static string Routes(string lineId) => $"routes/{lineId}";

    public static string StopsOfRoute(string routeId) => $"stops-of-route/{routeId}";

    public static string Schedules(string lineId) => $"schedules/{lineId}";

    public static string Stop(string stopId) => $"stop/{stopId}";
}
