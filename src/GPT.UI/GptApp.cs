using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GPT.UI;

/// <summary>
/// The host and the services every app project uses, only the data folder differs per platform.
/// </summary>
public static class GptApp
{
    /// <summary>
    /// Builds the host of the app. Call <c>Start()</c> on it and dispose it when the app exits.
    /// </summary>
    /// <param name="databaseDirectory">The full path to the persistent data folder of the app.</param>
    public static HostApplicationBuilder CreateHostBuilder(string databaseDirectory)
    {
        // The empty builder has no files, environment or logging to read, which are not needed on a phone.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());

        builder.AddGpt(databaseDirectory);

        return builder;
    }

    /// <summary>
    /// Register the services every app uses, OASA is the only provider for now. View models are not registered:
    /// each app creates its own with the services it resolves.
    /// </summary>
    public static HostApplicationBuilder AddGpt(this HostApplicationBuilder builder, string databaseDirectory)
    {
        var services = builder.Services;

        services
            .AddSingleton(TimeProvider.System)
            .AddBusFeature()
            .AddBookmarksFeature()
            .AddStorage(databaseDirectory);

        return builder;
    }
}
