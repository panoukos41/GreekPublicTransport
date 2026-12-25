using Flurl.Http;
using Flurl.Http.Testing;
using GPT.Common.Storage;
using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using GPT.Primitives;
using Microsoft.Extensions.Time.Testing;

namespace GPT.Tests.Features.Bus.Oasa;

/// <summary>
/// The time to live of the <see cref="OasaBusProvider"/> cache, with a stop (one small OASA request) and a fake OASA.
/// </summary>
/// <remarks>
/// The fake OASA (<see cref="HttpTest"/>) is made in each test: it follows the async flow, and the test does not
/// run in the one of the constructor.
/// </remarks>
public sealed class OasaBusProviderCacheTests : IAsyncDisposable
{
    private static readonly TimeSpan TimeToLive = TimeSpan.FromDays(7);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"gpt-tests-{Guid.NewGuid():N}.sqlite3");
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 10, 28, 12, 0, 0, TimeSpan.Zero));
    private readonly DocumentStorage _cache;
    private readonly OasaBusProvider _provider;

    public OasaBusProviderCacheTests()
    {
        _cache = new DocumentStorage(_path, multiTenanted: true);
        _provider = new OasaBusProvider(new OasaBusClient(new FlurlClient()), _cache, new OasaCacheOptions { TimeToLive = TimeToLive }, _time);
    }

    [Test]
    public async Task A_fresh_copy_comes_from_the_cache()
    {
        using var oasa = new HttpTest();
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");
        await Get("1");

        _time.Advance(TimeToLive - TimeSpan.FromMinutes(1));
        var stop = await Get("1");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(1);
        await Assert.That(stop.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ");
    }

    [Test]
    public async Task A_stale_copy_is_loaded_again_and_replaced()
    {
        using var oasa = new HttpTest();
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");
        await Get("1");

        _time.Advance(TimeToLive);
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ (ΝΕΑ)");
        var stop = await Get("1");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(2);
        await Assert.That(stop.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ (ΝΕΑ)");

        // The new copy is fresh again.
        var again = await Get("1");
        await Assert.That(oasa.CallLog.Count).IsEqualTo(2);
        await Assert.That(again.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ (ΝΕΑ)");
    }

    [Test]
    public async Task A_stale_copy_is_used_when_OASA_can_not_be_reached()
    {
        using var oasa = new HttpTest();
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");
        await Get("1");

        _time.Advance(TimeToLive + TimeSpan.FromDays(30));
        oasa.SimulateTimeout().SimulateTimeout().SimulateTimeout();
        var stop = await Get("1");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(4);
        await Assert.That(stop.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ");
    }

    // A stop alone comes without a street from OASA, the one the stops of a route gave is kept.
    [Test]
    public async Task A_stop_loaded_again_keeps_its_street()
    {
        using var oasa = new HttpTest();
        await _cache.ForTenant(OasaBusProvider.Tenant).Set([new Stop
        {
            Id = "1",
            Description = new() { Greek = "ΟΜΟΝΟΙΑ" },
            Location = new GeoLocation(23.73, 37.98),
            Street = "ΣΤΑΔΙΟΥ",
        }]);
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");

        var stop = await Get("1");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(1);
        await Assert.That(stop.Street).IsEqualTo("ΣΤΑΔΙΟΥ");
    }

    // Each provider is a tenant of the bus storage: the same id of another provider is another document.
    [Test]
    public async Task Another_provider_with_the_same_id_does_not_clash()
    {
        using var oasa = new HttpTest();
        var other = _cache.ForTenant("other");
        await other.Set([new Stop { Id = "1", Description = new() { Greek = "ΑΛΛΗ" } }]);
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");

        var stop = await Get("1");
        var others = await other.Find<Stop>("1");

        await Assert.That(stop.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ");
        await Assert.That(others.IsOk(out var found) ? found.Description.Greek : null).IsEqualTo("ΑΛΛΗ");
    }

    [Test]
    public async Task A_reset_set_is_loaded_again_and_the_others_are_not()
    {
        using var oasa = new HttpTest();
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ", "1");
        RespondWithStop(oasa, "ΣΥΝΤΑΓΜΑ", "2");
        await Get("1");
        await Get("2");

        await _provider.Reset(OasaCacheKeys.Stop("1"));
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ (ΝΕΑ)", "1");
        var reset = await Get("1");
        await Get("2");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(3);
        await Assert.That(reset.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ (ΝΕΑ)");
    }

    // A reset keeps the data: offline it is still there.
    [Test]
    public async Task Resetting_all_keeps_the_data_for_offline()
    {
        using var oasa = new HttpTest();
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");
        await Get("1");

        await _provider.Reset();
        oasa.SimulateTimeout().SimulateTimeout().SimulateTimeout();
        var stop = await Get("1");

        await Assert.That(oasa.CallLog.Count).IsEqualTo(4);
        await Assert.That(stop.Description.Greek).IsEqualTo("ΟΜΟΝΟΙΑ");
    }

    [Test]
    public async Task Clearing_deletes_the_OASA_data_only()
    {
        using var oasa = new HttpTest();
        var other = _cache.ForTenant("other");
        await other.Set([new Stop { Id = "1", Description = new() { Greek = "ΑΛΛΗ" } }]);
        RespondWithStop(oasa, "ΟΜΟΝΟΙΑ");
        await Get("1");

        await _provider.Clear();
        oasa.SimulateTimeout().SimulateTimeout().SimulateTimeout();
        var result = await _provider.GetStop("1");

        await Assert.That(result.IsOk()).IsFalse();
        await Assert.That((await other.Find<Stop>("1")).IsOk()).IsTrue();
    }

    [Test]
    public async Task Nothing_cached_and_OASA_can_not_be_reached_is_a_problem()
    {
        using var oasa = new HttpTest();
        oasa.SimulateTimeout().SimulateTimeout().SimulateTimeout();

        var result = await _provider.GetStop("1");

        await Assert.That(result.IsOk()).IsFalse();
    }

    public async ValueTask DisposeAsync()
    {
        await _cache.DisposeAsync();
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(_path)!, Path.GetFileName(_path) + "*"))
        {
            File.Delete(file);
        }
    }

    // As getStopNameAndXY answers.
    private static void RespondWithStop(HttpTest oasa, string name, string id = "1") => oasa.RespondWith($$"""
        [{"stop_id":"{{id}}","stop_descr":"{{name}}","stop_descr_matrix_eng":"OMONOIA","stop_heading":"-1","stop_lat":"37.98","stop_lng":"23.73"}]
        """);

    private async Task<Stop> Get(string id)
    {
        var result = await _provider.GetStop(id);
        if (!result.IsOk(out var stop, out var problem))
        {
            throw new InvalidOperationException($"The stop did not load: {problem.Detail}", problem.Exception);
        }
        return stop;
    }
}
