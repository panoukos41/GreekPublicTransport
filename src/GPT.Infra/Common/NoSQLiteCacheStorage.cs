using NoSQLite;
using System.Reactive.Disposables;
using System.Reactive.Linq;

namespace GPT.Common;

public sealed class NoSQLiteCacheStorage : ICacheStorage
{
    private readonly NoSQLiteConnection db;
    //private readonly NoSQLiteTable docs;

    public NoSQLiteCacheStorage(NoSQLiteConnection db)
    {
        this.db = db;
        //docs = db.GetTable();
    }

    private NoSQLiteTable GetTable<T>() => db.GetTable(typeof(T).Name);

    /// <inheritdoc/>
    public IObservable<T?> Find<T>(string key)
    {
        return Observable.Create<T?>(o =>
        {
            var item = GetTable<T>().Find<T>(key);
            o.OnNext(item);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<T[]> FindMany<T>(IEnumerable<string> keys)
    {
        return Observable.Create<T[]>(o =>
        {
            var items = GetTable<T>().FindMany<T>(keys, false).ToArray();
            o.OnNext(items);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<IDictionary<string, T?>> FindPairs<T>(IEnumerable<string> keys)
    {
        return Observable.Create<IDictionary<string, T?>>(o =>
        {
            var pairs = GetTable<T>().FindPairs<T>(keys);
            o.OnNext(pairs);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<Void> Set<T>(string key, T item)
    {
        return Observable.Create<Void>(o =>
        {
            GetTable<T>().Insert(key, item);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<Void> Set<T>(IDictionary<string, T> items)
    {
        return Observable.Create<Void>(o =>
        {
            GetTable<T>().InsertMany(items);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<Void> Delete<T>(string key)
    {
        return Observable.Create<Void>(o =>
        {
            GetTable<T>().Remove(key);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<Void> Delete<T>(IEnumerable<string> keys)
    {
        return Observable.Create<Void>(o =>
        {
            GetTable<T>().RemoveMany(keys);
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    public IObservable<Void> Clear<T>()
    {
        return Observable.Create<Void>(o =>
        {
            GetTable<T>().Clear();
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    public IObservable<Void> Checkpoint()
    {
        return Observable.Create<Void>(o =>
        {
            db.Checkpoint();
            o.OnNext(Void.Value);
            o.OnCompleted();
            return Disposable.Empty;
        });
    }

    /// <inheritdoc/>
    /// <remarks>
    /// This will dispose the database so only dispose
    /// if you know you won't be using this class again
    /// eg: when the application shutdowns
    /// </remarks>
    public void Dispose()
    {
        db.Dispose();
    }
}
