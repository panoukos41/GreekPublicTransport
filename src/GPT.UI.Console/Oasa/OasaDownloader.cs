using Flurl.Http;
using GPT.Features.Bus;
using GPT.Common.Serialization;
using GPT.Features.Bus.Oasa;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace GPT.UI.Console.Oasa;

/// <summary>
/// The things that can be downloaded. A stage that needs the result of another one
/// reads it from the output directory when that stage is not part of the run.
/// </summary>
public enum Stage
{
    /// <summary>All master lines with their lines.</summary>
    MasterLines,
    /// <summary>The routes of every line. Needs <see cref="MasterLines"/>.</summary>
    Routes,
    /// <summary>The stops of every route, and the routes that pass from every stop. Needs <see cref="Routes"/>.</summary>
    Stops,
    /// <summary>The schedules of every line. Needs <see cref="MasterLines"/>.</summary>
    Schedules,
    /// <summary>
    /// Asks OASA for the routes of every stop (one request per stop). Only needed to see that data,
    /// <see cref="Stops"/> already works out the same routes from the route stops.
    /// Needs <see cref="Stops"/>. Not part of 'all'.
    /// </summary>
    StopRoutes,
    /// <summary>A snapshot of the live arrivals of every stop. Needs <see cref="Stops"/>.</summary>
    Arrivals,
}

/// <summary>
/// The options of a download run.
/// </summary>
/// <param name="Stages">The names of the stages to run, see <see cref="StageNames"/>. Empty runs the default ones.</param>
/// <param name="Output">Directory to write the data to. Default: &lt;working directory&gt;/artifacts/oasa.</param>
/// <param name="Concurrency">How many requests run at the same time.</param>
/// <param name="Raw">Save every response as the api returned it under <c>raw/</c> in the output directory.</param>
public sealed record DownloadOptions(string[] Stages, string? Output, int Concurrency, bool Raw = true)
{
    private static readonly Stage[] Default = [Stage.MasterLines, Stage.Routes, Stage.Stops, Stage.Schedules];

    /// <summary>
    /// The names accepted for <see cref="Stages"/>, 'lines' is the same as 'master-lines'.
    /// </summary>
    public static readonly string[] StageNames = ["all", "master-lines", "lines", "routes", "stops", "schedules", "stop-routes", "arrivals"];

    /// <summary>
    /// The selected stages in download order.
    /// </summary>
    public IReadOnlyList<Stage> GetStages()
    {
        if (Stages.Length == 0) return Default;

        var selected = new HashSet<Stage>();
        foreach (var name in Stages)
        {
            var key = name.Replace("-", "").Replace("_", "");

            if (key.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                selected.UnionWith(Enum.GetValues<Stage>().Where(static stage => stage is not Stage.StopRoutes));
            }
            else if (key.Equals("lines", StringComparison.OrdinalIgnoreCase))
            {
                selected.Add(Stage.MasterLines);
            }
            else if (Enum.TryParse<Stage>(key, ignoreCase: true, out var stage) && Enum.IsDefined(stage))
            {
                selected.Add(stage);
            }
            else
            {
                throw new ArgumentException($"Unknown stage '{name}'.", nameof(Stages));
            }
        }
        return [.. selected.Order()];
    }
}

/// <summary>
/// Downloads everything the <see cref="OasaBusClient"/> can bring and writes it as json files.
/// </summary>
public sealed class OasaDownloader(OasaBusClient client, RawCapture capture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(Options.Json) { WriteIndented = true };

    private readonly ConcurrentBag<string> failures = [];

    private MasterLine[]? masterLines;
    private Route[]? routes;
    private Stop[]? stops;
    private Schedule[]? schedules;
    private StopArrivals[]? arrivals;

    /// <summary>
    /// The lines of all master lines, the same instances so changes show in <see cref="masterLines"/>.
    /// </summary>
    private Line[] Lines => [.. masterLines!.SelectMany(static master => master.Lines)];

    public async Task<int> ExecuteAsync(DownloadOptions settings, CancellationToken cancellationToken)
    {
        var stages = settings.GetStages();
        var output = settings.Output ?? Path.Combine(Environment.CurrentDirectory, "artifacts", "oasa");
        Directory.CreateDirectory(output);
        capture.Directory = settings.Raw ? Path.Combine(output, "raw") : null;

        AnsiConsole.MarkupLineInterpolated($"[bold]Output:[/] {output}");
        AnsiConsole.MarkupLineInterpolated($"[bold]Stages:[/] {string.Join(", ", stages)}");

        // Read what the stages need and are not going to download.
        try
        {
            await LoadMissingInputs(output, stages);
        }
        catch (FileNotFoundException ex)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");
            return 1;
        }

        var started = Stopwatch.GetTimestamp();
        var timings = new Dictionary<string, double>();
        var dirty = new HashSet<string>();
        var exitCode = 0;

        try
        {
            await AnsiConsole
                .Progress()
                .AutoClear(false)
                .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(), new RemainingTimeColumn())
                .StartAsync(async progress =>
                {
                    var concurrency = Math.Max(1, settings.Concurrency);

                    foreach (var stage in stages)
                    {
                        var task = progress.AddTask(stage.ToString());
                        var start = Stopwatch.GetTimestamp();

                        await Run(stage, task, concurrency, dirty, cancellationToken);

                        timings[stage.ToString()] = Stopwatch.GetElapsedTime(start).TotalSeconds;
                    }
                });
        }
        catch (OperationCanceledException)
        {
            AnsiConsole.MarkupLine("[yellow]Canceled, writing what was downloaded.[/]");
        }
        catch (DownloadException ex)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");
            exitCode = 1;
        }
        finally
        {
            if (masterLines is not null && dirty.Contains("masterlines")) await Write(output, "masterlines", masterLines);
            if (routes is not null && dirty.Contains("routes")) await Write(output, "routes", routes);
            if (stops is not null && dirty.Contains("stops")) await Write(output, "stops", stops);
            if (schedules is not null && dirty.Contains("schedules")) await Write(output, "schedules", schedules);
            if (arrivals is not null && dirty.Contains("arrivals")) await Write(output, "arrivals", arrivals);

            await Write(output, "summary", new
            {
                Date = DateTimeOffset.Now,
                Stages = stages.Select(static s => s.ToString()),
                MasterLines = masterLines?.Length,
                Lines = masterLines?.Sum(static master => master.Lines.Length),
                Routes = routes?.Length,
                Stops = stops?.Length,
                Schedules = schedules?.Length,
                Arrivals = arrivals?.Length,
                Seconds = Stopwatch.GetElapsedTime(started).TotalSeconds,
                Timings = timings,
                Failures = failures.Order().ToArray(),
            });
        }

        AnsiConsole.MarkupLineInterpolated($"[bold green]Done[/] in {Stopwatch.GetElapsedTime(started).TotalSeconds:0.#}s: {masterLines?.Length} master lines, {routes?.Length} routes, {stops?.Length} stops, {schedules?.Length} schedules.");
        if (!failures.IsEmpty)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{failures.Count} requests failed[/], see summary.json.");
        }

        return exitCode;
    }

    private async Task Run(Stage stage, ProgressTask task, int concurrency, HashSet<string> dirty, CancellationToken ct)
    {
        switch (stage)
        {
            case Stage.MasterLines:
                task.MaxValue = 1;
                masterLines = [.. (await Call(c => client.GetMasterLines(c), ct)).OrderBy(static m => m.Id)];
                task.Increment(1);
                dirty.Add("masterlines");
                break;

            case Stage.Routes:
            {
                var found = new ConcurrentBag<Route>();
                await ForEach(task, Lines, concurrency, ct: ct, name: static line => line.Name, work: async (line, token) =>
                {
                    var result = await Call(c => client.GetRoutesForLine(line, c), token);
                    line.RouteIds = [.. result.Select(static r => r.Id)];
                    foreach (var route in result) found.Add(route);
                });
                routes = [.. found.DistinctBy(static r => r.Id).OrderBy(static r => r.Id)];
                dirty.Add("masterlines");
                dirty.Add("routes");
                break;
            }

            case Stage.Stops:
            {
                var found = new ConcurrentBag<Stop>();
                await ForEach(task, routes!, concurrency, ct: ct, name: static route => route.Id, work:async (route, token) =>
                {
                    var result = await Call(c => client.GetStopsForRoute(route, c), token);
                    route.StopIds = [.. result.Select(static s => s.Id)];
                    foreach (var stop in result) found.Add(stop);
                });
                stops = [.. found.DistinctBy(static s => s.Id).OrderBy(static s => s.Id)];

                // The routes of a stop are the routes that have it, no need to ask OASA.
                var routesByStop = routes!
                    .SelectMany(static route => route.StopIds.Distinct().Select(stopId => (StopId: stopId, RouteId: route.Id)))
                    .ToLookup(static pair => pair.StopId, static pair => pair.RouteId);
                foreach (var stop in stops)
                {
                    stop.RouteIds = [.. routesByStop[stop.Id].Order()];
                }

                dirty.Add("routes");
                dirty.Add("stops");
                break;
            }

            case Stage.Schedules:
            {
                var found = new ConcurrentBag<Schedule>();
                await ForEach(task, Lines, concurrency, ct: ct, name: static line => line.Name, work: async (line, token) =>
                {
                    var result = await Call(c => client.GetSchedules(line, c), token);
                    line.SchedulelIds = [.. result.Select(static s => s.Id)];
                    foreach (var schedule in result) found.Add(schedule);
                });
                schedules = [.. found.DistinctBy(static s => s.Id).OrderBy(static s => s.Id)];
                dirty.Add("masterlines");
                dirty.Add("schedules");
                break;
            }

            case Stage.StopRoutes:
                await ForEach(task, stops!, concurrency, ct: ct, name: static stop => stop.Id, work: async (stop, token) =>
                {
                    var result = await Call(c => client.GetRoutesForStop(stop, c), token);
                    stop.RouteIds = [.. result.Select(static r => r.Id)];
                });
                dirty.Add("stops");
                break;

            case Stage.Arrivals:
            {
                var found = new ConcurrentBag<StopArrivals>();
                await ForEach(task, stops!, concurrency, ct: ct, name: static stop => stop.Id, work: async (stop, token) =>
                {
                    found.Add(new(stop.Id, await Call(c => client.GetArrivals(stop, c), token)));
                });
                arrivals = [.. found.OrderBy(static a => a.StopId)];
                dirty.Add("arrivals");
                break;
            }
        }
    }

    private async Task LoadMissingInputs(string output, IReadOnlyList<Stage> stages)
    {
        if (masterLines is null && Needs(stages, Stage.MasterLines, Stage.Routes, Stage.Schedules))
            masterLines = await Read<MasterLine>(output, "masterlines", "master-lines");

        if (routes is null && Needs(stages, Stage.Routes, Stage.Stops))
            routes = await Read<Route>(output, "routes", "routes");

        if (stops is null && Needs(stages, Stage.Stops, Stage.StopRoutes, Stage.Arrivals))
            stops = await Read<Stop>(output, "stops", "stops");

        // An input is needed when a stage that uses it runs without the stage that makes it.
        static bool Needs(IReadOnlyList<Stage> stages, Stage produces, params Stage[] consumers)
        {
            var users = consumers.Where(consumer => consumer != produces);
            return !stages.Contains(produces) && users.Any(stages.Contains);
        }
    }

    private static async Task<T[]> Read<T>(string directory, string name, string stage)
    {
        var path = Path.Combine(directory, name + ".json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"{name}.json was not found in {directory}. Run 'oasa download {stage}' first.");
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T[]>(stream, JsonOptions) ?? [];
    }

    private async Task ForEach<T>(
        ProgressTask task,
        IReadOnlyCollection<T> items,
        int concurrency,
        Func<T, string> name,
        Func<T, CancellationToken, Task> work,
        CancellationToken ct)
    {
        task.MaxValue = Math.Max(1, items.Count);

        await Parallel.ForEachAsync(
            items,
            new ParallelOptions { MaxDegreeOfParallelism = concurrency, CancellationToken = ct },
            async (item, token) =>
            {
                try
                {
                    await work(item, token);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failures.Add($"{task.Description} {name(item)}: {ex.Message}");
                }
                finally
                {
                    task.Increment(1);
                }
            });
    }

    /// <summary>
    /// Runs the request until it works. Problems that can go away (no connection, timeouts, 5xx, 408, 429
    /// and 403, OASA answers it for a while when it gets a burst of requests) are tried again with a growing
    /// delay, any other problem is thrown as a <see cref="DownloadException"/>.
    /// </summary>
    private static async Task<T> Call<T>(Func<CancellationToken, Task<Result<T>>> request, CancellationToken ct, int retries = 5)
        where T : notnull
    {
        for (var attempt = 1; ; attempt++)
        {
            var result = await request(ct);
            if (result.IsOk(out var ok, out var problem)) return ok;

            var transient = problem.Exception is FlurlHttpException { StatusCode: null or 403 or 408 or 429 or >= 500 };
            if (!transient || attempt > retries) throw new DownloadException(problem);

            await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
        }
    }

    private static async Task Write<T>(string directory, string name, T value)
    {
        var path = Path.Combine(directory, name + ".json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, value, JsonOptions);
    }

    private sealed record StopArrivals(string StopId, RouteArrival[] Arrivals);
}

/// <summary>
/// A request that failed for good.
/// </summary>
public sealed class DownloadException(Problem problem) : Exception(problem.ToString(), problem.Exception);
