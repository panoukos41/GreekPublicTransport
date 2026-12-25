using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using R3;

namespace GPT.UI.Features.Bus;

/// <summary>
/// A stop, the lines that call there, when their next buses arrive and when their next trip leaves (today, or the
/// first of tomorrow).
/// </summary>
/// <remarks>
/// A line number shows once, though OASA lists a route per direction and variant: the route with the soonest
/// bus, else the one with the smallest id. Arrivals are live: <see cref="Refresh"/> asks for them again,
/// <see cref="StartUpdates"/> does it on an interval until the result is disposed (a view starts it while it is
/// shown). The timetables load after the arrivals, a line without one has no next departure.
/// </remarks>
public sealed class StopViewModel : ViewModelBase
{
    private readonly OasaBusProvider _oasa;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, Schedule[]> _schedules = [];
    // The lines whose timetables were asked for, loaded or not.
    private readonly HashSet<string> _asked = [];
    private Route[] _routes = [];
    private bool _loaded;
    private Dictionary<string, int[]> _minutes = [];

    public StopViewModel(OasaBusProvider oasa, TimeProvider timeProvider)
    {
        _oasa = oasa;
        _timeProvider = timeProvider;

        Title = Stop.Select(static stop => stop is null ? null : TitleOf(stop)).ToBindableReactiveProperty<string?>();

        Disposables.Add(Title);
        Disposables.Add(Stop);
        Disposables.Add(Routes);
        Disposables.Add(Updated);
        Disposables.Add(Loading);
        Disposables.Add(Refreshing);
    }

    public BindableReactiveProperty<Stop?> Stop { get; } = new();

    /// <summary>
    /// The title of the stop (its name), null until it is loaded.
    /// </summary>
    public BindableReactiveProperty<string?> Title { get; }

    /// <summary>
    /// The title of <paramref name="stop"/>, eg: to show one before it is loaded.
    /// </summary>
    public static string TitleOf(Stop stop) => stop.Description.ToString();

    /// <summary>
    /// One route per line number: the ones with a bus coming (soonest first), then the ones with a trip leaving
    /// (soonest first, tomorrow's after today's), then the rest.
    /// </summary>
    public BindableReactiveProperty<StopRoute[]> Routes { get; } = new([]);

    /// <summary>
    /// When the arrivals were last asked for, null before the first time.
    /// </summary>
    public BindableReactiveProperty<DateTimeOffset?> Updated { get; } = new();

    /// <summary>
    /// True while the stop and its routes load.
    /// </summary>
    public BindableReactiveProperty<bool> Loading { get; } = new();

    /// <summary>
    /// True while the arrivals are asked for.
    /// </summary>
    public BindableReactiveProperty<bool> Refreshing { get; } = new();

    /// <summary>
    /// Reads the stop and its routes again (they are not trusted from an earlier visit), then its arrivals and
    /// the timetables of its lines. Once loaded it does nothing, after a failure it loads what is missing.
    /// </summary>
    public async ValueTask Load(string stopId, CancellationToken ct = default)
    {
        if (_loaded) return;

        Loading.Value = true;
        try
        {
            if (Stop.Value is not { } stop)
            {
                if (!TryGet(await _oasa.GetStop(stopId, ct), out stop)) return;
                Stop.Value = stop;
            }

            if (!TryGet(await _oasa.GetRoutesForStop(stop, ct), out var routes)) return;
            _routes = routes;
            _loaded = true;
            Show();
        }
        finally
        {
            Loading.Value = false;
        }

        await Refresh(ct);
        await LoadSchedules(ct);
    }

    /// <summary>
    /// Asks for the arrivals again.
    /// </summary>
    public async ValueTask Refresh(CancellationToken ct = default)
    {
        if (Stop.Value is not { } stop) return;

        Refreshing.Value = true;
        try
        {
            if (!TryGet(await _oasa.GetArrivals(stop, ct), out var arrivals)) return;

            _minutes = arrivals.ToDictionary(static arrival => arrival.RouteId, static arrival => arrival.Minutes);
            Updated.Value = _timeProvider.GetLocalNow();
            Show();
        }
        finally
        {
            Refreshing.Value = false;
        }
    }

    /// <summary>
    /// The line of <paramref name="route"/>, eg: to open its master line; null when it can not be read.
    /// </summary>
    public async ValueTask<Line?> LineOf(StopRoute route, CancellationToken ct = default) =>
        TryGet(await _oasa.GetLine(route.Route.LineId, ct), out var line) ? line : null;

    /// <summary>
    /// Asks for the arrivals every <paramref name="period"/> until the result is disposed.
    /// </summary>
    /// <param name="period">Defaults to 20 seconds.</param>
    public IDisposable StartUpdates(TimeSpan? period = null) => Observable
        .Interval(period ?? TimeSpan.FromSeconds(20), _timeProvider)
        .SubscribeAwait(async (_, ct) => await Refresh(ct), AwaitOperation.Drop);

    // One line at a time, the stop page shows what it has while the rest load; a failed one has no departure.
    private async ValueTask LoadSchedules(CancellationToken ct)
    {
        foreach (var lineId in _routes.Select(static route => route.LineId).Distinct())
        {
            if (_asked.Contains(lineId)) continue;

            if ((await _oasa.GetLine(lineId, ct)).IsOk(out var line)
                && (await _oasa.GetSchedules(line, ct)).IsOk(out var schedules))
            {
                _schedules[lineId] = schedules;
            }
            if (ct.IsCancellationRequested) return;

            _asked.Add(lineId);
            Show();
        }
    }

    private void Show()
    {
        var now = _timeProvider.GetLocalNow();
        var routes = _routes
            .Select(route => new StopRoute(route, [.. _minutes.GetValueOrDefault(route.Id, []).Order()], NextDeparture(route, now), now, !_asked.Contains(route.LineId)))
            .GroupBy(static route => route.Name)
            .Select(static line => line
                .OrderBy(static route => route.Minutes.Length > 0 ? route.Minutes[0] : int.MaxValue)
                .ThenBy(static route => long.TryParse(route.Route.Id, out var id) ? id : long.MaxValue)
                .First());

        Routes.Value =
        [
            .. routes
                .OrderBy(static route => route.Minutes.Length > 0 ? 0 : route.Departure is not null ? 1 : 2)
                .ThenBy(static route => route.Minutes.Length > 0 ? route.Minutes[0] : 0)
                .ThenBy(static route => route.Departure?.At ?? DateTimeOffset.MaxValue)
                .ThenBy(static route => route.Name, StringComparer.CurrentCulture),
        ];
    }

    // The next trip from the end the route starts at: from the start for outbound, from the terminal for inbound.
    private (ScheduleLeg Leg, DateTimeOffset At)? NextDeparture(Route route, DateTimeOffset now) =>
        _schedules.TryGetValue(route.LineId, out var schedules)
            ? ScheduleTimes.NextDeparture(schedules, route.Direction == RouteDirection.Inbound ? static s => s.Come : static s => s.Go, now)
            : null;

    /// <summary>
    /// A route that calls at the stop, in how many minutes its next buses arrive (soonest first) and when its
    /// next trip leaves from its start (today, or the first of tomorrow).
    /// </summary>
    /// <param name="Now">When it was made, to tell today from tomorrow.</param>
    /// <param name="LoadingDeparture">The timetable of the line is still loading: with no bus coming it may still have a
    /// departure.</param>
    public sealed record StopRoute(Route Route, int[] Minutes, (ScheduleLeg Leg, DateTimeOffset At)? Departure, DateTimeOffset Now, bool LoadingDeparture = false)
    {
        /// <summary>
        /// The number of the line, eg: 214.
        /// </summary>
        public string Name => Route.Name ?? "";

        public string Description => Route.Description.ToString();

        /// <summary>
        /// When the next bus arrives (<c>now</c>, <c>3 min</c>), null when no bus is coming.
        /// </summary>
        public string? Next => Minutes.Length == 0 ? null : Minutes[0] <= 0 ? "now" : $"{Minutes[0]} min";

        /// <summary>
        /// When the buses after it arrive (<c>12, 25</c>), null when there are none.
        /// </summary>
        public string? Later => Minutes.Length > 1 ? string.Join(", ", Minutes.Skip(1)) : null;

        /// <summary>
        /// When the next trip leaves from the start of the route (<c>21:30</c>), null when there is none.
        /// </summary>
        public string? NextDeparture => Departure is { } departure ? ScheduleTimes.Text(departure.Leg) : null;

        /// <summary>
        /// <c>departs</c> for a trip today, <c>tomorrow</c> for the first of tomorrow.
        /// </summary>
        public string DepartureDay => Departure is { } departure && departure.At.Date > Now.Date ? "tomorrow" : "departs";
    }
}
