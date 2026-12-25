using Flurl.Http;
using Flurl.Http.Testing;
using GPT.Features.Bus.Oasa;

namespace GPT.Tests.Features.Bus.Oasa;

/// <summary>
/// <see cref="OasaBusClient"/> with the data as OASA sends it, one case per shape seen.
/// </summary>
/// <remarks>
/// OASA sent its codes as text, and since December 2026 as numbers.
/// </remarks>
public sealed class OasaBusClientTests
{
    private readonly OasaBusClient _client = new(new FlurlClient());

    [Test]
    [Arguments("""[{"route_code":"5751","veh_code":"16101","btime2":"14"}]""")]
    [Arguments("""[{"route_code":5751,"veh_code":16101,"btime2":14}]""")]
    public async Task Arrivals_are_read_from_text_and_numbers(string json)
    {
        using var oasa = new HttpTest();
        oasa.RespondWith(json);

        var arrivals = Ok(await _client.GetArrivals("60010"));

        await Assert.That(arrivals).HasSingleItem();
        await Assert.That(arrivals[0].RouteId).IsEqualTo("5751");
        await Assert.That(arrivals[0].Minutes).IsEquivalentTo([14]);
    }

    [Test]
    [Arguments("""[{"RouteCode":"5751","LineCode":"808","hidden":"0","RouteDescr":"ΠΡΟΥΣΣΗΣ - ΑΒΕΡΩΦ","RouteDescrEng":"PROUSSIS - AVEROF","RouteType":"2","RouteDistance":"10200.72","LineID":"813","LineDescr":"ΑΒΕΡΩΦ - ΠΡΟΥΣΣΗΣ","LineDescrEng":"AVEROF - PROYSSIS","MasterLineCode":"7"}]""")]
    [Arguments("""[{"RouteCode":5751,"LineCode":808,"hidden":0,"RouteDescr":"ΠΡΟΥΣΣΗΣ - ΑΒΕΡΩΦ","RouteDescrEng":"PROUSSIS - AVEROF","RouteType":2,"RouteDistance":10200.72,"LineID":"813","LineDescr":"ΑΒΕΡΩΦ - ΠΡΟΥΣΣΗΣ","LineDescrEng":"AVEROF - PROYSSIS","MasterLineCode":7}]""")]
    public async Task Routes_of_a_stop_are_read_from_text_and_numbers(string json)
    {
        using var oasa = new HttpTest();
        oasa.RespondWith(json);

        var routes = Ok(await _client.GetRoutesForStop("60010"));

        await Assert.That(routes).HasSingleItem();
        await Assert.That(routes[0].Id).IsEqualTo("5751");
        await Assert.That(routes[0].LineId).IsEqualTo("808");
        await Assert.That(routes[0].Name).IsEqualTo("813");
    }

    private static T Ok<T>(Result<T> result) where T : notnull => result.IsOk(out var value, out var problem)
        ? value
        : throw new InvalidOperationException($"OASA could not be read: {problem.Detail}", problem.Exception);
}
