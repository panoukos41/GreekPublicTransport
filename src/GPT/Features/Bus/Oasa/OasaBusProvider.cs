using GPT.Common;
using GPT.Common.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace GPT.Features.Bus.Oasa;

/// <summary>
/// The OASA bus data of the app: finds it in the <see cref="StorageServices.Bus"/> storage (tenant <c>oasa</c>), or else loads it from OASA (the
/// <see cref="OasaBusClient"/> maps it to our models), caches it and returns it. Live data (arrivals) always
/// comes from OASA.
/// </summary>
/// <remarks>
/// Each set it caches (the master lines, the routes of a line, ...) has a <see cref="CacheEntry"/> with when it
/// was saved. A set older than <see cref="OasaCacheOptions.TimeToLive"/> is loaded again and replaces the old one;
/// when OASA can not be reached the old one is returned, the app works offline.
/// A cache that fails to read or write is ignored, the result then comes from OASA.
/// When a second provider comes, the public methods are the start of a common interface.
/// </remarks>
public sealed class OasaBusProvider(OasaBusClient client, [FromKeyedServices(StorageServices.Bus)] DocumentStorage bus, OasaCacheOptions options, TimeProvider timeProvider)
{
    /// <summary>
    /// The tenant of OASA in the bus storage.
    /// </summary>
    public const string Tenant = "oasa";

    private readonly DocumentStorage cache = bus.ForTenant(Tenant);

    /// <inheritdoc cref="OasaBusClient.GetMasterLines"/>
    public Task<Result<MasterLine[]>> GetMasterLines(CancellationToken ct = default) =>
        Cached(
            key: OasaCacheKeys.MasterLines,
            read: c => cache.FindAll<MasterLine>(c),
            isHit: static masters => masters.Length > 0,
            fetch: c => client.GetMasterLines(c),
            replace: async (masters, c) =>
            {
                await cache.Clear<MasterLine>(c);
                return await cache.Set(masters, c);
            },
            ct);

    /// <inheritdoc cref="OasaBusClient.GetMasterLine"/>
    public async Task<Result<MasterLine>> GetMasterLine(string masterLineId, CancellationToken ct = default)
    {
        var result = await GetMasterLines(ct);
        if (!result.IsOk(out var masters, out var problem)) return problem;

        return masters.FirstOrDefault(master => master.Id == masterLineId) is { } found
            ? found
            : Problem.NotFound with { Detail = $"The master line '{masterLineId}' does not exist." };
    }

    /// <inheritdoc cref="OasaBusClient.GetLines"/>
    public async Task<Result<Line[]>> GetLines(CancellationToken ct = default)
    {
        var result = await GetMasterLines(ct);
        if (!result.IsOk(out var masters, out var problem)) return problem;

        return masters.SelectMany(static master => master.Lines).ToArray();
    }

    /// <inheritdoc cref="OasaBusClient.GetLine"/>
    public async Task<Result<Line>> GetLine(string lineId, CancellationToken ct = default)
    {
        var result = await GetLines(ct);
        if (!result.IsOk(out var lines, out var problem)) return problem;

        return lines.FirstOrDefault(line => line.Id == lineId) is { } found
            ? found
            : Problem.NotFound with { Detail = $"The line '{lineId}' does not exist." };
    }

    /// <inheritdoc cref="OasaBusClient.GetRoutesForLine(Line, CancellationToken)"/>
    public Task<Result<Route[]>> GetRoutesForLine(Line line, CancellationToken ct = default)
    {
        var lineId = line.Id;
        return Cached(
            key: OasaCacheKeys.Routes(lineId),
            read: c => cache.Query<Route>(route => route.LineId == lineId, c),
            isHit: static routes => routes.Length > 0,
            fetch: c => client.GetRoutesForLine(line, c),
            // Routes come and go (detours), the old ones of the line are removed.
            replace: async (routes, c) =>
            {
                await cache.Delete<Route>(route => route.LineId == lineId, c);
                return await cache.Set(routes, c);
            },
            ct);
    }

    /// <summary>
    /// Find the stops of a route in the order the route visits them. The stop ids are kept on the
    /// <paramref name="route"/> once they are known.
    /// </summary>
    public Task<Result<Stop[]>> GetStopsForRoute(Route route, CancellationToken ct = default) =>
        Cached(
            key: OasaCacheKeys.StopsOfRoute(route.Id),
            read: async c => route.StopIds.Length > 0 && await ReadStops(route, c) is { } stops ? stops : Array.Empty<Stop>(),
            isHit: static stops => stops.Length > 0,
            fetch: c => client.GetStopsForRoute(route, c),
            // The stops of a route are the full ones (with the street), they count as fresh for GetStop too.
            replace: async (stops, c) =>
            {
                route.StopIds = [.. stops.Select(static stop => stop.Id)];
                var saved = timeProvider.GetUtcNow();
                await cache.Set(stops, c);
                await cache.Set(stops.Select(stop => new CacheEntry(OasaCacheKeys.Stop(stop.Id), saved)), c);
                return await cache.Set([route], c);
            },
            ct);

    /// <inheritdoc cref="OasaBusClient.GetSchedules(Line, CancellationToken)"/>
    public Task<Result<Schedule[]>> GetSchedules(Line line, CancellationToken ct = default)
    {
        var lineId = line.Id;
        return Cached(
            key: OasaCacheKeys.Schedules(lineId),
            read: c => cache.Query<Schedule>(schedule => schedule.LineId == lineId, c),
            isHit: static schedules => schedules.Length > 0,
            fetch: c => client.GetSchedules(line, c),
            replace: async (schedules, c) =>
            {
                await cache.Delete<Schedule>(schedule => schedule.LineId == lineId, c);
                return await cache.Set(schedules, c);
            },
            ct);
    }

    /// <inheritdoc cref="OasaBusClient.GetStop"/>
    public Task<Result<Stop>> GetStop(string stopId, CancellationToken ct = default) =>
        Cached(
            key: OasaCacheKeys.Stop(stopId),
            read: c => cache.Find<Stop>(stopId, c),
            isHit: static _ => true,
            fetch: c => client.GetStop(stopId, c),
            // OASA gives a stop alone with less than the stops of a route (no street, no public id): a stored stop
            // is patched with what it gives, so the rest stays, and read back.
            replace: async (stop, c) => (await cache.Find<Stop>(stopId, c)).IsOk()
                ? await cache.Patch<Stop>(stopId, patch => patch
                    .Set(static x => x.Description, stop.Description)
                    .Set(static x => x.Location, stop.Location)
                    .Set(static x => x.Heading, stop.Heading), c)
                : await cache.Set([stop], c),
            ct,
            readBack: true);

    /// <summary>
    /// Marks a cached set stale (one of <see cref="OasaCacheKeys"/>), or all of them when <paramref name="key"/> is
    /// null: the next time it is asked for it is loaded from OASA again. The data stays meanwhile, for offline.
    /// </summary>
    public Task<Result<None>> Reset(string? key = null, CancellationToken ct = default) => key is null
        ? cache.Clear<CacheEntry>(ct)
        : cache.Delete<CacheEntry>(key, ct);

    /// <summary>
    /// Deletes all OASA data (the <see cref="Tenant"/> of the bus storage); other providers and the user data stay.
    /// </summary>
    public Task<Result<None>> Clear(CancellationToken ct = default) => cache.ClearTenant(ct);

    /// <inheritdoc cref="OasaBusClient.GetRoutesForStop(Stop, CancellationToken)"/>
    /// <remarks>Not stored yet, it is one small request.</remarks>
    public Task<Result<Route[]>> GetRoutesForStop(Stop stop, CancellationToken ct = default) =>
        client.GetRoutesForStop(stop, ct);

    /// <inheritdoc cref="OasaBusClient.GetArrivals(Stop, CancellationToken)"/>
    public Task<Result<RouteArrival[]>> GetArrivals(Stop stop, CancellationToken ct = default) =>
        client.GetArrivals(stop, ct);

    /// <summary>
    /// The stops of the route from the cache, null when one of them is missing.
    /// </summary>
    private async Task<Stop[]?> ReadStops(Route route, CancellationToken ct)
    {
        var result = await cache.FindMany<Stop>(route.StopIds.Distinct(), ct);
        if (!result.IsOk(out var found)) return null;

        var byId = found.ToDictionary(static stop => stop.Id);
        return route.StopIds.All(byId.ContainsKey)
            ? [.. route.StopIds.Select(id => byId[id])]
            : null;
    }

    /// <summary>
    /// Returns what <paramref name="read"/> finds when it is a hit and the set under <paramref name="key"/> is
    /// younger than the time to live. Otherwise fetches it, replaces the cached set and returns it (the stored one
    /// when <paramref name="readBack"/>, for a replace that patches); when the fetch fails an old hit is returned
    /// instead of the problem.
    /// </summary>
    private async Task<Result<T>> Cached<T>(
        string key,
        Func<CancellationToken, Task<Result<T>>> read,
        Func<T, bool> isHit,
        Func<CancellationToken, Task<Result<T>>> fetch,
        Func<T, CancellationToken, Task<Result<None>>> replace,
        CancellationToken ct,
        bool readBack = false)
        where T : notnull
    {
        var now = timeProvider.GetUtcNow();
        var stored = await read(ct);
        var hasHit = stored.IsOk(out var hit) && isHit(hit);
        if (hasHit && await IsFresh(key, now, ct)) return hit!;

        var fetched = await fetch(ct);
        if (!fetched.IsOk(out var value, out var problem)) return hasHit ? hit! : problem;

        // todo: Log when the cache fails to write.
        if (!(await replace(value, ct)).IsOk()) return value;

        await cache.Set([new CacheEntry(key, now)], ct);
        return readBack && (await read(ct)).IsOk(out var saved) ? saved : value;
    }

    // A set saved before the entries existed has none, it counts as stale.
    private async Task<bool> IsFresh(string key, DateTimeOffset now, CancellationToken ct) =>
        (await cache.Find<CacheEntry>(key, ct)).IsOk(out var entry)
        && now - entry.Saved < options.TimeToLive;
}
