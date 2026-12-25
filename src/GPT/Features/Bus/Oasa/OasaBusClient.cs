using Flurl;
using Flurl.Http;
using GPT.Common;
using System.Globalization;

namespace GPT.Features.Bus.Oasa;

/// <summary>
/// Client to retrieve Lines/Routes/Schedules/Stops and Arrivals from the OASA network.
/// </summary>
/// <remarks>
/// Every method wraps its request with <see cref="Result.From{T}(Func{Task{T}})"/>, a failed request
/// is a <see cref="Problem"/> that holds the exception. Ids that do not exist are a
/// <c>Problem.NotFound</c> problem.
/// </remarks>
public sealed class OasaBusClient
{
    // On Android parallel requests to OASA fail to decrypt now and then (SslException: BAD_DECRYPT, the
    // same request works alone), so the requests go one at a time there.
    private static readonly SemaphoreSlim? Gate = OperatingSystem.IsAndroid() ? new(1, 1) : null;

    private readonly IFlurlClient _client;

    public OasaBusClient(IFlurlClient client) => _client = client;

    private IFlurlRequest Request(string act) => _client
        .Request("https://telematics.oasa.gr/api/")
        .SetQueryParam("act", act);

    /// <summary>
    /// Find all available bus lines.
    /// </summary>
    /// <remarks>
    /// Uses the webGetLinesWithMLInfo endpoint, it returns the same lines as
    /// webGetLines plus the master line info.
    /// </remarks>
    public Task<Result<Line[]>> GetLines(CancellationToken ct = default) =>
        Result.From<Line[]>(async () =>
        {
            var dtos = await Request("webGetLinesWithMLInfo").ReadJsonAsync<LineMlDto[]>(ct, gate: Gate)
                ?? throw new InvalidDataException("OASA returned no lines.");

            return [.. dtos.Select(MapLine)];
        });

    /// <summary>
    /// Find a specific bus line.
    /// </summary>
    public async Task<Result<Line>> GetLine(string lineId, CancellationToken ct = default)
    {
        var result = await GetLines(ct);
        if (!result.IsOk(out var lines, out var problem)) return problem;

        return lines.FirstOrDefault(line => line.Id == lineId) is { } found
            ? found
            : Problem.NotFound with { Detail = $"The line '{lineId}' does not exist." };
    }

    /// <summary>
    /// Find all master lines, the lines a passenger knows by number, each with the
    /// lines (variants) that belong to it.
    /// </summary>
    /// <remarks>
    /// Merges the webGetMasterLines and webGetLinesWithMLInfo endpoints by master line code.
    /// </remarks>
    public Task<Result<MasterLine[]>> GetMasterLines(CancellationToken ct = default) =>
        Result.From<MasterLine[]>(async () =>
        {
            var masters = Request("webGetMasterLines").ReadJsonAsync<MasterLineDto[]>(ct, gate: Gate);
            var lines = Request("webGetLinesWithMLInfo").ReadJsonAsync<LineMlDto[]>(ct, gate: Gate);
            await Task.WhenAll(masters, lines);

            var masterDtos = masters.Result ?? throw new InvalidDataException("OASA returned no master lines.");
            var lineDtos = lines.Result ?? throw new InvalidDataException("OASA returned no lines.");

            var linesByMaster = lineDtos.Select(MapLine).ToLookup(static line => line.MasterLineCode);
            var result = new List<MasterLine>(masterDtos.Length);

            foreach (var dto in masterDtos)
            {
                result.Add(new MasterLine
                {
                    Id = dto.MasterLineCode,
                    Name = dto.MasterLineId,
                    Description = new()
                    {
                        English = dto.DescriptionEn,
                        Greek = dto.DescriptionGr
                    },
                    SdcCode = dto.SdcCode,
                    IsComplex = dto.IsComplex,
                    Lines = [.. linesByMaster[dto.MasterLineCode]],
                });
            }

            // Lines of a master line that the master line endpoint does not list.
            var known = masterDtos.Select(static dto => dto.MasterLineCode).ToHashSet();
            foreach (var group in linesByMaster.Where(group => group.Key is { } key && !known.Contains(key)))
            {
                var first = group.First();
                result.Add(new MasterLine
                {
                    Id = group.Key!,
                    Name = first.Name,
                    Description = first.Description,
                    SdcCode = first.SdcCode,
                    Lines = [.. group],
                });
            }

            return [.. result];
        });

    /// <summary>
    /// Find a specific master line.
    /// </summary>
    public async Task<Result<MasterLine>> GetMasterLine(string masterLineId, CancellationToken ct = default)
    {
        var result = await GetMasterLines(ct);
        if (!result.IsOk(out var masters, out var problem)) return problem;

        return masters.FirstOrDefault(master => master.Id == masterLineId) is { } found
            ? found
            : Problem.NotFound with { Detail = $"The master line '{masterLineId}' does not exist." };
    }

    /// <summary>
    /// Find all available routes for a line id.
    /// </summary>
    public Task<Result<Route[]>> GetRoutesForLine(string lineId, string lineName, CancellationToken ct = default) =>
        Result.From<Route[]>(async () =>
        {
            var dtos = await Request("webGetRoutes").SetQueryParam("p1", lineId).ReadJsonAsync<RouteDto[]>(ct, gate: Gate) ?? [];

            return [.. dtos.Select(dto => new Route
            {
                Id = dto.RouteCode,
                LineId = lineId,
                Name = lineName,
                Description = new()
                {
                    English = dto.DescriptionEn,
                    Greek = dto.DescriptionGr
                },
                Direction = GetDirection(dto.RouteType),
                Distance = dto.Distance,
            })];
        });

    /// <summary>
    /// Find all available stops for a route id, in the order the route visits them.
    /// </summary>
    public Task<Result<Stop[]>> GetStopsForRoute(string routeId, CancellationToken ct = default) =>
        Result.From<Stop[]>(async () =>
        {
            var dtos = await Request("webGetStops").SetQueryParam("p1", routeId).ReadJsonAsync<RouteDto.Stop[]>(ct, gate: Gate) ?? [];

            return [.. dtos.Select(static dto => new Stop
            {
                Id = dto.StopCode,
                Description = new()
                {
                    English = dto.DescriptionEn,
                    Greek = dto.DescriptionGr
                },
                Location = GeoLocation.TryCreate(dto.Longitude, dto.Latitude, out var location) ? location : null,
                PublicId = dto.PublicId,
                Street = dto.Street,
                // OASA uses -1 when there is no heading.
                Heading = dto.Heading is >= 0 ? dto.Heading : null,
                // Always "0" in the data we downloaded.
                IsAmea = dto.IsAmea == "1",
            })];
        });

    /// <summary>
    /// Find all available schedules for a line id and a name combination.
    /// </summary>
    /// <remarks>
    /// The array is empty for lines OASA has no schedules for.
    /// </remarks>
    public Task<Result<Schedule[]>> GetSchedules(string lineId, string name, CancellationToken ct = default) =>
        Result.From<Schedule[]>(async () =>
        {
            var days = await Request("getScheduleDaysMasterline").SetQueryParam("p1", lineId).ReadJsonAsync<ScheduleDto[]>(ct, gate: Gate) ?? [];

            var timetables = await Task.WhenAll(days.Select(async dto => (
                Day: dto,
                Timetable: await Request("getSchedLines")
                    .SetQueryParam("p1", name)
                    .SetQueryParam("p2", dto.SdcCode)
                    .SetQueryParam("p3", lineId)
                    .ReadJsonAsync<ScheduleTimetableDto>(ct, gate: Gate))));

            return [.. timetables.Select(x => new Schedule
            {
                Id = Schedule.CreateId(lineId, name, x.Day.SdcCode),
                LineId = lineId,
                Name = name,
                SdcCode = x.Day.SdcCode,
                Description = new()
                {
                    English = x.Day.SdcDescrEng,
                    Greek = x.Day.SdcDescrGr
                },
                Days = OasaScheduleDays.Parse(x.Day.SdcDescrEng),
                Go = MapEntries(x.Timetable?.Go),
                Come = MapEntries(x.Timetable?.Come),
            })];
        });

    /// <summary>
    /// Find a bus stop for a stop id.
    /// </summary>
    /// <remarks>
    /// Works for every stop OASA knows, also stops no route uses at the moment.
    /// </remarks>
    public async Task<Result<Stop>> GetStop(string stopId, CancellationToken ct = default)
    {
        var result = await Result.From<Stop[]>(async () =>
        {
            // OASA answers null for an id it does not know.
            var dtos = await Request("getStopNameAndXY").SetQueryParam("p1", stopId).ReadJsonAsync<StopDto[]>(ct, gate: Gate) ?? [];

            return [.. dtos.Select(static dto => new Stop
            {
                Id = dto.StopCode,
                Description = new()
                {
                    English = dto.DescriptionEn,
                    Greek = dto.DescriptionGr
                },
                Location = GeoLocation.TryCreate(dto.Longitude, dto.Latitude, out var location) ? location : null,
                // OASA uses -1 when there is no heading.
                Heading = dto.Heading is >= 0 ? dto.Heading : null,
            })];
        });
        if (!result.IsOk(out var stops, out var problem)) return problem;

        return stops.Length > 0
            ? stops[0]
            : Problem.NotFound with { Detail = $"The stop '{stopId}' does not exist." };
    }

    /// <summary>
    /// Find all available routes for a stop id.
    /// </summary>
    public Task<Result<Route[]>> GetRoutesForStop(string stopId, CancellationToken ct = default) =>
        Result.From<Route[]>(async () =>
        {
            var dtos = await Request("webRoutesForStop").SetQueryParam("p1", stopId).ReadJsonAsync<StopDto.Route[]>(ct, gate: Gate) ?? [];

            return [.. dtos
                .Where(static route => route.Hidden == "0")
                .Select(static dto => new Route
                {
                    Id = dto.RouteCode,
                    Name = dto.LineId,
                    LineId = dto.LineCode,
                    Description = new()
                    {
                        English = dto.DescriptionEn,
                        Greek = dto.DescriptionGr
                    },
                    Direction = GetDirection(dto.RouteType),
                    Distance = dto.Distance,
                })];
        });

    /// <summary>
    /// Find bus/route arrival times for a stop id.
    /// </summary>
    /// <remarks>
    /// The array is empty when no bus is coming.
    /// </remarks>
    public Task<Result<RouteArrival[]>> GetArrivals(string stopId, CancellationToken ct = default) =>
        Result.From<RouteArrival[]>(async () =>
        {
            // OASA answers null when no bus is coming.
            var dtos = await Request("getStopArrivals").SetQueryParam("p1", stopId).ReadJsonAsync<ArrivalDto[]>(ct, gate: Gate) ?? [];

            return [.. dtos
                .GroupBy(static x => x.RouteCode)
                .Select(static group => new RouteArrival
                {
                    RouteId = group.Key,
                    Minutes = group.Select(static x => x.Time).ToArray()
                })];
        });

    /// <inheritdoc cref="GetRoutesForLine(string, string, CancellationToken)"/>
    public Task<Result<Route[]>> GetRoutesForLine(Line line, CancellationToken ct = default) => GetRoutesForLine(line.Id, line.Name, ct);

    /// <inheritdoc cref="GetStopsForRoute(string, CancellationToken)"/>
    public Task<Result<Stop[]>> GetStopsForRoute(Route route, CancellationToken ct = default) => GetStopsForRoute(route.Id, ct);

    /// <inheritdoc cref="GetSchedules(string, string, CancellationToken)"/>
    public Task<Result<Schedule[]>> GetSchedules(Line line, CancellationToken ct = default) => GetSchedules(line.Id, line.Name, ct);

    /// <inheritdoc cref="GetRoutesForStop(string, CancellationToken)"/>
    public Task<Result<Route[]>> GetRoutesForStop(Stop stop, CancellationToken ct = default) => GetRoutesForStop(stop.Id, ct);

    /// <inheritdoc cref="GetArrivals(string, CancellationToken)"/>
    public Task<Result<RouteArrival[]>> GetArrivals(Stop stop, CancellationToken ct = default) => GetArrivals(stop.Id, ct);

    // ---- mapping ----

    private static Line MapLine(LineMlDto dto) => new()
    {
        Id = dto.LineCode,
        Name = dto.LineId,
        Description = new()
        {
            English = dto.DescriptionEn,
            Greek = dto.DescriptionGr
        },
        MasterLineCode = dto.MasterLineCode,
        SdcCode = dto.SdcCode,
        IsMaster = dto.MasterFlag == "1",
        Variant = GetVariant(dto.DescriptionGr),
    };

    private static LineVariant GetVariant(string description)
    {
        if (description.Contains("(ΚΥΚΛΙΚΗ", StringComparison.Ordinal)) return LineVariant.Circular;
        if (description.Contains("(ΑΠΟ", StringComparison.Ordinal)) return LineVariant.From;
        if (description.Contains("(ΕΩΣ", StringComparison.Ordinal)) return LineVariant.To;
        return LineVariant.Other;
    }

    private static RouteDirection? GetDirection(string routeType) => routeType switch
    {
        "1" => RouteDirection.Outbound,
        "2" => RouteDirection.Inbound,
        _ => null,
    };

    private static ScheduleEntry[] MapEntries(ScheduleEntryDto[]? dtos)
    {
        if (dtos is null) return [];

        return [.. dtos.Select(static dto => new ScheduleEntry
        {
            Order = dto.Order,
            First = MapLeg(dto.Line1, dto.Start1, dto.End1, dto.Note1),
            Second = MapLeg(dto.Line2, dto.Start2, dto.End2, dto.Note2),
        })];
    }

    private static ScheduleLeg? MapLeg(string? lineId, string? start, string? end, string? note)
    {
        if (start is null || end is null) return null;

        return new ScheduleLeg
        {
            LineId = lineId,
            Start = ParseServiceTime(start),
            End = ParseServiceTime(end),
            Note = note,
        };
    }

    /// <summary>
    /// OASA sends times as dates on 1900-01-01 (1900-01-02 after midnight).
    /// </summary>
    private static TimeSpan ParseServiceTime(string value)
    {
        var date = DateTime.ParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        return date - new DateTime(1900, 1, 1);
    }
}
