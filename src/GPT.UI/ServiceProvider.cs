using Flurl.Http;
using GPT.App;
using GPT.Bus;
using GPT.Bus.Oasa;
using GPT.Common;
using Jab;
using NoSQLite;
using P41.Navigation;
using System.Text.Json;

namespace GPT;

// Main Services
[Singleton<IFlurlClient, FlurlClient>]
[Singleton<IBookmarkStorage>(Factory = nameof(GetIBookmarkStorage))]
[Singleton<ICacheStorage>(Factory = nameof(GetICacheStorage))]
[Singleton<IBusClient>(Factory = nameof(GetIBusClient))]
[Singleton<INavigationHost>(Factory = nameof(GetNavigationHost))]

[Singleton<NoSQLiteConnection>(Factory = nameof(GetNoSQLiteConnection))]

// Options
[Singleton<JsonSerializerOptions>(Factory = nameof(GetJsonSerializerOptions))]
[Singleton<IPreferencesProvider>(Factory = nameof(GetSettings))]

// ViewModels
[Transient<BookmarkViewModel>]
[Transient<LineCollectionViewModel>]
[Transient<LineDetailsViewModel>]
[Transient<StopDetailsViewModel>]

[ServiceProvider]
public abstract partial class ServiceProvider
{
    private static JsonSerializerOptions GetJsonSerializerOptions()
    {
        return Options.Json;
    }

    private NoSQLiteConnection GetNoSQLiteConnection()
    {
        var path = Path.Combine(DatabaseDirectory, "gpt.sqlite3");
        return new NoSQLiteConnection(path);
    }

    private IBookmarkStorage GetIBookmarkStorage(NoSQLiteConnection connection)
    {
        var path = Path.Combine(DatabaseDirectory, "gpt.bookmark.sqlite3");
        connection = new NoSQLiteConnection(path, Options.Json);
        return new NoSQLiteBookmarkStorage(connection);
    }

    private ICacheStorage GetICacheStorage(INavigationHost navigationHost, NoSQLiteConnection connection)
    {
        var path = Path.Combine(DatabaseDirectory, "gpt.oasa.cache.sqlite3");
        connection = new NoSQLiteConnection(path, Options.Json);
        return new NoSQLiteCacheStorage(connection);
    }

    private IBusClient GetIBusClient(INavigationHost navigationHost, IFlurlClient flurlClient)
    {
        return new OasaBusCliecnt(flurlClient);
    }

    /// <summary>
    /// The full path to the database directory.
    /// </summary>
    protected abstract string DatabaseDirectory { get; }

    /// <summary>
    /// The platform specific navigation host.
    /// </summary>
    protected abstract INavigationHost GetNavigationHost();

    protected abstract IPreferencesProvider GetSettings();
}
