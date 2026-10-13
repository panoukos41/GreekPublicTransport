namespace GPT.App;

public class BookmarkViewModel : ViewModelBase
{
    public BookmarkViewModel(IBookmarkStorage storage)
    {
        Load = ReactiveCommand.CreateFromObservable<BookmarkId, Bookmark>(id =>
            storage.Find(id.Value).WhereNotNull());

        //Load.BindTo(this, x => x.Bookmark);
    }

    public ReactiveCommand<BookmarkId, Bookmark> Load { get; }
}
