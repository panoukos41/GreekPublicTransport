using GPT.Common.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace GPT.Features.Bookmarks;

/// <summary>
/// The bookmarks of the user, in the <see cref="StorageServices.User"/> storage.
/// </summary>
public sealed class BookmarkStorage([FromKeyedServices(StorageServices.User)] DocumentStorage documents)
{
    /// <summary>
    /// The bookmarks in the order the user gave them.
    /// </summary>
    public async Task<Result<Bookmark[]>> List(CancellationToken ct = default)
    {
        var result = await documents.FindAll<Bookmark>(ct);
        if (!result.IsOk(out var items, out var problem)) return problem;

        return items.OrderBy(static bookmark => bookmark.Order).ToArray();
    }

    /// <summary>
    /// Saves <paramref name="bookmark"/>: a new one goes last, a saved one keeps its place.
    /// </summary>
    public async Task<Result<None>> Save(Bookmark bookmark, CancellationToken ct = default)
    {
        var result = await List(ct);
        if (!result.IsOk(out var items, out var problem)) return problem;

        var order = items.FirstOrDefault(item => item.Id == bookmark.Id)?.Order
            ?? (items.Length == 0 ? 0 : items[^1].Order + 1);
        return await documents.Set([bookmark with { Order = order }], ct);
    }

    /// <summary>
    /// Saves the order of <paramref name="bookmarks"/>, the first one first.
    /// </summary>
    public Task<Result<None>> Reorder(IEnumerable<Bookmark> bookmarks, CancellationToken ct = default) =>
        documents.Set(bookmarks.Select(static (bookmark, index) => bookmark with { Order = index }), ct);

    public Task<Result<None>> Remove(string id, CancellationToken ct = default) => documents.Delete<Bookmark>(id, ct);
}
