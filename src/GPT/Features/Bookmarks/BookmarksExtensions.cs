using GPT.Features.Bookmarks;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class BookmarksExtensions
{
    /// <summary>
    /// Register the bookmark slice services, they are kept in the user storage (<see cref="StorageServices.AddStorage"/>).
    /// </summary>
    public static IServiceCollection AddBookmarksFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<BookmarkStorage>();
        return services;
    }
}
