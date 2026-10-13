using GPT.App;
using NoSQLite;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace GPT.Common;

public class NoSQLiteBookmarkStorage : IBookmarkStorage
{
    private readonly NoSQLiteConnection db;
    private readonly NoSQLiteTable docs;

    public NoSQLiteBookmarkStorage(NoSQLiteConnection db)
    {
        this.db = db;
        docs = db.GetTable(nameof(Bookmark));
    }

    public IObservable<Bookmark[]> List()
    {
        return Observable.Create<Bookmark[]>(o =>
        {
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<bool> Contains(string id)
    {
        return Observable.Create<bool>(o =>
        {
            var exists = id is not null && docs.Exists(id);
            o.OnNext(exists);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<Bookmark?> Find(string id)
    {
        return Observable.Create<Bookmark?>(o =>
        {
            var bookmark = docs.Find<Bookmark>(id);
            o.OnNext(bookmark);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<Void> Add(Bookmark bookmark)
    {
        return Observable.Create<Void>(o =>
        {
            docs.Insert(bookmark.Id.Value, bookmark);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<Void> Remove(string id)
    {
        return Observable.Create<Void>(o =>
        {
            docs.Remove(id);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<Void> Clear()
    {
        return Observable.Create<Void>(o =>
        {
            docs.Clear();
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }
}
