using System.Reactive.Linq;

namespace GPT;

public static class ResultExtensions
{
    /// <summary>
    /// Convert an observable of T to an observable of Result<T>.
    /// </summary>
    public static IObservable<Result<T>> ToResult<T>(this IObservable<T> observable) where T : notnull
    {
        return observable
            .Select(static r => new Result<T>.Ok(r))
            .CatchProblem();
    }

    /// <summary>
    /// Subscribe and execute a Match operation on a observable of <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="observable">The observable to subscribe on.</param>
    /// <param name="ok">The action to execute on the ok value.</param>
    /// <param name="er">The action to execute on the er value.</param>
    /// <returns>
    /// A reference to an interface that allows observers to stop receiving notifications
    /// before the provider has finished sending them.
    /// </returns>
    public static IDisposable Match<T>(this IObservable<Result<T>> observable, Action<T> ok, Action<Problem> er)
        where T : notnull
    {
        return observable.Subscribe(new ResultObserver<T>(ok, er));
    }

    /// <summary>
    /// Make sure to catch all exceptions and convert them to a <see cref="Problem"/>
    /// for the <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="observable">The observable to put the catch on.</param>
    /// <returns>The observable sequence.</returns>
    public static IObservable<Result<T>> CatchProblem<T>(this IObservable<Result<T>> observable)
        where T : notnull
    {
        return observable.Catch<Result<T>, Exception>(static ex => Observable.Return(new Result<T>.Er(ex)));
    }

    /// <summary>
    /// Make sure to catch all exceptions and convert them to a <see cref="Problem"/>
    /// for the <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="observable">The observable to put the catch on.</param>
    /// <returns>The observable sequence.</returns>
    public static IObservable<Result<T>> OnProblem<T>(this IObservable<Result<T>> observable, Action<Problem> er)
        where T : notnull
    {
        return observable
            .Catch<Result<T>, Exception>(ex =>
            {
                er(ex);
                return Observable.Return(new Result<T>.Er(ex));
            });
    }

    /// <summary>
    /// Make sure to catch all exceptions and convert them to a <see cref="Problem"/>
    /// for the <see cref="Result{T}"/>.
    /// </summary>
    /// <param name="observable">The observable to put the catch on.</param>
    /// <returns>The observable sequence.</returns>
    public static IObservable<Result<T>> OnProblem<T, TException>(this IObservable<Result<T>> observable, Action<Problem> er)
        where T : notnull
    {
        return observable
            .Catch<Result<T>, Exception>(ex =>
            {
                if (ex is TException)
                {
                    er(ex);
                }
                return Observable.Return(new Result<T>.Er(ex));
            });
    }
}
