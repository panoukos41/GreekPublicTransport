using R3;
using GPT.Features.Bookmarks;

namespace GPT.UI.Features.Bookmarks;

/// <summary>
/// Adds the bookmark a page offers, or changes the hint of a saved one, or removes it.
/// </summary>
public sealed class BookmarkViewModel : ViewModelBase
{
    private readonly BookmarkStorage _storage;

    public BookmarkViewModel(BookmarkStorage storage)
    {
        _storage = storage;

        Disposables.Add(Bookmark);
        Disposables.Add(IsSaved);
        Disposables.Add(Hint);
    }

    /// <summary>
    /// The bookmark the page offered, with its name as it is now.
    /// </summary>
    public BindableReactiveProperty<Bookmark?> Bookmark { get; } = new();

    public BindableReactiveProperty<bool> IsSaved { get; } = new();

    /// <summary>
    /// The hint the user can change, the one the page offered or the saved one.
    /// </summary>
    public BindableReactiveProperty<string?> Hint { get; } = new();

    /// <summary>
    /// Shows <paramref name="offered"/>, with the hint of the user when it is saved.
    /// </summary>
    public async Task Load(Bookmark offered, CancellationToken ct = default)
    {
        Bookmark.Value = offered;
        Hint.Value = offered.Hint;
        if (!TryGet(await _storage.List(ct), out var bookmarks)) return;

        if (bookmarks.FirstOrDefault(bookmark => bookmark.Id == offered.Id) is { } saved)
        {
            Hint.Value = saved.Hint;
            IsSaved.Value = true;
        }
    }

    /// <summary>
    /// Saves the bookmark with <see cref="Hint"/>, false when it failed.
    /// </summary>
    public async Task<bool> Save(CancellationToken ct = default)
    {
        if (Bookmark.Value is not { } bookmark) return false;

        var hint = string.IsNullOrWhiteSpace(Hint.Value) ? null : Hint.Value.Trim();
        return TryGet(await _storage.Save(bookmark with { Hint = hint }, ct), out _);
    }

    public async Task<bool> Remove(CancellationToken ct = default) =>
        Bookmark.Value is { } bookmark && TryGet(await _storage.Remove(bookmark.Id, ct), out _);
}
