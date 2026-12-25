using Flurl.Http;
using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class BusExtensions
{
    /// <summary>
    /// Register the bus slice services.
    /// </summary>
    public static IServiceCollection AddBusFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<IFlurlClient>(static _ => new FlurlClient());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new OasaCacheOptions());
        services.TryAddSingleton<OasaBusClient>();
        services.TryAddSingleton<OasaBusProvider>();
        return services;
    }
}
