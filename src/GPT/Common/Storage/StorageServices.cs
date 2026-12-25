using GPT.Common.Storage;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class StorageServices
{
    /// <summary>
    /// The key of the bus data downloaded from the providers (file <c>gpt.bus.sqlite3</c>): it can always be
    /// downloaded again, so clearing it never loses anything of the user. Each provider is a tenant
    /// (<see cref="DocumentStorage.ForTenant"/>, eg: <c>oasa</c>): ids of two providers can not clash and one
    /// provider can be cleared alone.
    /// </summary>
    public const string Bus = "bus";

    /// <summary>
    /// The key of the data of the user (file <c>gpt.user.sqlite3</c>): bookmarks, and later settings; apart from
    /// the bus data so clearing that never touches it.
    /// </summary>
    public const string User = "user";

    /// <summary>
    /// Register the two SQLite files of the app as keyed <see cref="DocumentStorage"/>s: <see cref="Bus"/> and <see cref="User"/>.
    /// </summary>
    /// <param name="databaseDirectory">The full path to the database directory.</param>
    public static IServiceCollection AddStorage(this IServiceCollection services, string databaseDirectory)
    {
        services.TryAddKeyedSingleton(Bus, (_, _) => new DocumentStorage(Path.Combine(databaseDirectory, "gpt.bus.sqlite3"), multiTenanted: true));
        services.TryAddKeyedSingleton(User, (_, _) => new DocumentStorage(Path.Combine(databaseDirectory, "gpt.user.sqlite3")));
        return services;
    }
}
