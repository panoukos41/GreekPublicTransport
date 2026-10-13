namespace GPT.App;

public interface IBookmarkStorage
{
    public IObservable<Bookmark[]> List();

    public IObservable<bool> Contains(string id);

    public IObservable<Bookmark?> Find(string id);

    public IObservable<Void> Add(Bookmark bookmark);

    public IObservable<Void> Remove(string id);

    public IObservable<Void> Clear();
}
