namespace GPT.App;

public sealed class BookmarkCollectionViewModel : ViewModelBase, IDisposable
{
    private readonly SourceCache<Bookmark, BookmarkId> bookmarks = new(static b => b.Id);
    private readonly CompositeDisposable disposables = new();

    public BookmarkCollectionViewModel(IBookmarkStorage storage)
    {
        Bookmakrs = bookmarks
            .Connect()
            .RefCount();

        storage.List()
            .Subscribe(b => bookmarks.AddOrUpdate(b))
            .DisposeWith(disposables);
    }

    public IObservable<IChangeSet<Bookmark, BookmarkId>> Bookmakrs { get; }

    public void Dispose()
    {
        disposables.Dispose();
        bookmarks.Dispose();
    }
}
