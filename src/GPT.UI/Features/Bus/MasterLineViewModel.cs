using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using R3;

namespace GPT.UI.Features.Bus;

/// <summary>
/// A master line with the routes and the stops of one of its lines, and the timetables of that line.
/// </summary>
/// <remarks>
/// Routes come per line and stops per route, both loaded when asked for: <see cref="ShowLine"/> loads the routes
/// and the timetables of a line, <see cref="ShowRoute"/> the stops of a route. Which section or timetable is
/// shown is up to the view.
/// </remarks>
public sealed class MasterLineViewModel : ViewModelBase
{
    private readonly OasaBusProvider _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ReactiveProperty<(string Id, string? RouteId)?> _line = new();
    private readonly ReactiveProperty<string?> _routeId = new();

    public MasterLineViewModel(OasaBusProvider repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;

        // A new line or route cancels the loading of the previous one.
        Disposables.Add(_line
            .Where(static line => line is not null)
            .SubscribeAwait(async (line, ct) => await LoadLine(line!.Value.Id, line.Value.RouteId, ct), AwaitOperation.Switch));
        Disposables.Add(_routeId
            .Where(static id => id is not null)
            .SubscribeAwait(async (id, ct) => await LoadRoute(id!, ct), AwaitOperation.Switch));

        Title = Master.Select(static master => master is null ? null : TitleOf(master)).ToBindableReactiveProperty<string?>();

        Disposables.Add(Title);
        Disposables.Add(_line);
        Disposables.Add(_routeId);
        Disposables.Add(Master);
        Disposables.Add(Line);
        Disposables.Add(Routes);
        Disposables.Add(Route);
        Disposables.Add(Stops);
        Disposables.Add(Timetables);
        Disposables.Add(Today);
        Disposables.Add(Loading);
        Disposables.Add(LoadingStops);
    }

    public BindableReactiveProperty<MasterLine?> Master { get; } = new();

    /// <summary>
    /// The title of the master line (<c>214: ...</c>), null until it is loaded.
    /// </summary>
    public BindableReactiveProperty<string?> Title { get; }

    /// <summary>
    /// The title of <paramref name="master"/>, eg: to show one before it is loaded.
    /// </summary>
    public static string TitleOf(MasterLine master) => $"{master.Name}: {master.Description}";

    /// <summary>
    /// The line whose routes and timetables are loaded.
    /// </summary>
    public BindableReactiveProperty<Line?> Line { get; } = new();

    /// <summary>
    /// The routes of <see cref="Line"/>, outbound first.
    /// </summary>
    public BindableReactiveProperty<Route[]> Routes { get; } = new([]);

    /// <summary>
    /// The route whose stops are loaded.
    /// </summary>
    public BindableReactiveProperty<Route?> Route { get; } = new();

    /// <summary>
    /// The stops of <see cref="Route"/>, in the order the route visits them.
    /// </summary>
    public BindableReactiveProperty<StopItem[]> Stops { get; } = new([]);

    /// <summary>
    /// The timetables of <see cref="Line"/>, one per schedule in the order of the week (unknown days last).
    /// </summary>
    public BindableReactiveProperty<Timetable[]> Timetables { get; } = new([]);

    /// <summary>
    /// The timetable that runs today, the one with fewest days when more do (Friday before Monday to Friday).
    /// </summary>
    public BindableReactiveProperty<Timetable?> Today { get; } = new();

    /// <summary>
    /// True while the master line, or the routes and timetables of a line, load.
    /// </summary>
    public BindableReactiveProperty<bool> Loading { get; } = new();

    public BindableReactiveProperty<bool> LoadingStops { get; } = new();

    /// <summary>
    /// Reads the master line again (its lines are not trusted from an earlier visit) and shows its main line, or
    /// <paramref name="lineId"/> at <paramref name="routeId"/>.
    /// </summary>
    public async ValueTask Load(string masterLineId, string? lineId = null, string? routeId = null, CancellationToken ct = default)
    {
        if (Master.Value is not null) return;

        Result<MasterLine> result;
        Loading.Value = true;
        try
        {
            result = await _repository.GetMasterLine(masterLineId, ct);
        }
        finally
        {
            // Before the line is shown: it sets Loading itself while its routes load.
            Loading.Value = false;
        }

        if (!TryGet(result, out var master)) return;

        Master.Value = master;
        var main = master.Lines.FirstOrDefault(line => line.Id == lineId)
            ?? master.Lines.FirstOrDefault(static line => line.Variant is LineVariant.Circular or LineVariant.Other)
            ?? master.Lines.FirstOrDefault();
        if (main is not null) ShowLine(main.Id, main.Id == lineId ? routeId : null);
    }

    /// <summary>
    /// Loads again what could not be loaded: the master line, the routes and the timetables of its line, or the
    /// stops of the route.
    /// </summary>
    public async ValueTask Retry(string masterLineId, CancellationToken ct = default)
    {
        if (Master.Value is null) await Load(masterLineId, ct: ct);
        else if (Routes.Value.Length == 0) _line.ForceNotify();
        else _routeId.ForceNotify();
    }

    /// <summary>
    /// Loads the routes and the timetables of a line of the master line, then the stops of <paramref name="routeId"/>,
    /// else of its first route; the line shown only shows the route.
    /// </summary>
    public void ShowLine(string lineId, string? routeId = null)
    {
        if (routeId is not null && Line.Value?.Id == lineId && Routes.Value.Any(route => route.Id == routeId)) ShowRoute(routeId);
        else _line.Value = (lineId, routeId);
    }

    /// <summary>
    /// Loads the stops of a route of <see cref="Line"/>.
    /// </summary>
    public void ShowRoute(string routeId) => _routeId.Value = routeId;

    private async ValueTask LoadLine(string lineId, string? routeId, CancellationToken ct)
    {
        if (Master.Value?.Lines.FirstOrDefault(line => line.Id == lineId) is not { } line) return;

        Loading.Value = true;
        try
        {
            Line.Value = line;
            Routes.Value = [];
            Route.Value = null;
            Stops.Value = [];
            Timetables.Value = [];
            Today.Value = null;

            var routesTask = _repository.GetRoutesForLine(line, ct);
            var schedulesTask = _repository.GetSchedules(line, ct);
            await Task.WhenAll(routesTask, schedulesTask);
            if (ct.IsCancellationRequested) return;

            if (TryGet(await schedulesTask, out var schedules))
            {
                var timetables = schedules
                    .OrderBy(static schedule => schedule.Days.IsEmpty ? 7 : ScheduleText.DayIndex(schedule.Days[0]))
                    .Select(CreateTimetable)
                    .ToArray();
                var today = _timeProvider.GetLocalNow().DayOfWeek;

                Timetables.Value = timetables;
                var running = ScheduleTimes.RunningOn(timetables.Select(static timetable => timetable.Schedule), today);
                Today.Value = timetables.FirstOrDefault(timetable => timetable.Schedule == running) ?? timetables.FirstOrDefault();
            }

            if (TryGet(await routesTask, out var routes))
            {
                // The direction is what stays; a route id comes and goes with detours.
                Routes.Value = [.. routes.OrderBy(static route => route.Direction)];
                if ((Routes.Value.FirstOrDefault(route => route.Id == routeId) ?? Routes.Value.FirstOrDefault()) is { } first) ShowRoute(first.Id);
            }
        }
        finally
        {
            Loading.Value = false;
        }
    }

    private async ValueTask LoadRoute(string routeId, CancellationToken ct)
    {
        if (Routes.Value.FirstOrDefault(route => route.Id == routeId) is not { } route) return;

        LoadingStops.Value = true;
        try
        {
            Route.Value = route;
            Stops.Value = [];

            var result = await _repository.GetStopsForRoute(route, ct);
            if (ct.IsCancellationRequested || !TryGet(result, out var stops)) return;

            Stops.Value = [.. stops.Select(static (stop, index) => new StopItem(index + 1, stop))];
        }
        finally
        {
            LoadingStops.Value = false;
        }
    }

    private Timetable CreateTimetable(Schedule schedule) => new(
        schedule,
        ScheduleText.Days(schedule),
        Times(schedule.Go),
        Times(schedule.Come),
        [
            .. schedule.Go.Concat(schedule.Come)
                .Select(static entry => (entry.First ?? entry.Second)?.Note)
                .OfType<string>()
                .Where(static note => !string.IsNullOrWhiteSpace(note))
                .Distinct(),
        ]);

    // The second leg of a trip (the vehicle goes on) is not shown yet.
    private TimeItem[] Times(ScheduleEntry[] entries)
    {
        var legs = ScheduleTimes.Departures(entries);
        var next = ScheduleTimes.Next(legs, _timeProvider.GetLocalNow().TimeOfDay);
        // After the last trip of the day the next one is the first, tomorrow.
        if (next < 0 && legs.Length > 0) next = 0;

        return
        [
            .. legs.Select((leg, index) => new TimeItem(
                ScheduleTimes.Text(leg),
                !string.IsNullOrWhiteSpace(leg.Note),
                index == next)),
        ];
    }

    /// <summary>
    /// A stop of the route and its place in it.
    /// </summary>
    public sealed record StopItem(int Number, Stop Stop)
    {
        public string Name => Stop.Description.ToString();

        public string? Street => Stop.Street;
    }

    /// <summary>
    /// A time of a timetable, <paramref name="HasNote"/> when its trip has a note and <paramref name="IsNext"/>
    /// for the next departure from when the timetable was loaded.
    /// </summary>
    public sealed record TimeItem(string Text, bool HasNote, bool IsNext)
    {
        public string Display => HasNote ? Text + "*" : Text;
    }

    /// <summary>
    /// The trips of a schedule: from the starting point (<paramref name="Departures"/>) and from the terminal
    /// (<paramref name="Returns"/>), with the notes of the trips.
    /// </summary>
    /// <param name="Days">The days of the schedule as text, eg: <c>Mon - Fri</c>.</param>
    public sealed record Timetable(Schedule Schedule, string Days, TimeItem[] Departures, TimeItem[] Returns, string[] Notes);
}
