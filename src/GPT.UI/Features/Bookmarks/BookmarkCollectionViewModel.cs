using R3;
using GPT.Features.Bookmarks;

namespace GPT.UI.Features.Bookmarks;

/// <summary>
/// The bookmarks of the user in their order, which they can change.
/// </summary>
public sealed class BookmarkCollectionViewModel : ViewModelBase
{
    private readonly BookmarkStorage _storage;

    public BookmarkCollectionViewModel(BookmarkStorage storage)
    {
        _storage = storage;

        IsEmpty = Bookmarks.Select(static bookmarks => bookmarks.Length == 0).ToBindableReactiveProperty();

        Disposables.Add(IsEmpty);
        Disposables.Add(Bookmarks);
    }

    public BindableReactiveProperty<Bookmark[]> Bookmarks { get; } = new([]);

    public BindableReactiveProperty<bool> IsEmpty { get; }

    public async Task Load(CancellationToken ct = default)
    {
        if (TryGet(await _storage.List(ct), out var bookmarks))
        {
            Bookmarks.Value = bookmarks;
        }
    }

    /// <summary>
    /// Moves <paramref name="bookmark"/> one place up (<paramref name="by"/> -1) or down (1).
    /// </summary>
    public async Task Move(Bookmark bookmark, int by, CancellationToken ct = default)
    {
        var bookmarks = Bookmarks.Value.ToList();
        var index = bookmarks.FindIndex(item => item.Id == bookmark.Id);
        var to = index + by;
        if (index < 0 || to < 0 || to >= bookmarks.Count) return;

        (bookmarks[index], bookmarks[to]) = (bookmarks[to], bookmarks[index]);
        Bookmarks.Value = [.. bookmarks];
        TryGet(await _storage.Reorder(bookmarks, ct), out _);
    }

    public async Task Remove(Bookmark bookmark, CancellationToken ct = default)
    {
        if (TryGet(await _storage.Remove(bookmark.Id, ct), out _))
        {
            Bookmarks.Value = [.. Bookmarks.Value.Where(item => item.Id != bookmark.Id)];
        }
    }
}
