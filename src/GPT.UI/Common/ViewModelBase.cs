using R3;

namespace GPT.UI.Common;

public abstract class ViewModelBase : IDisposable
{
    protected ViewModelBase()
    {
        ErrorMessage = Error
            .Select(static problem => problem is null ? null : problem.Detail ?? problem.Title ?? problem.Type)
            .ToBindableReactiveProperty<string?>();

        Disposables.Add(Error);
        Disposables.Add(ErrorMessage);
    }

    protected CompositeDisposable Disposables { get; } = new();

    /// <summary>
    /// The problem of the last failed load, null when it worked.
    /// </summary>
    public BindableReactiveProperty<Problem?> Error { get; } = new();

    /// <summary>
    /// A text to show for <see cref="Error"/>, null when there is none.
    /// </summary>
    public BindableReactiveProperty<string?> ErrorMessage { get; }

    public void Dispose()
    {
        Disposables.Dispose();
    }

    /// <summary>
    /// Sets <see cref="Error"/> from <paramref name="result"/> and returns the value when it is ok.
    /// </summary>
    protected bool TryGet<T>(Result<T> result, out T value) where T : notnull
    {
        if (result.IsOk(out var ok, out var problem))
        {
            Error.Value = null;
            value = ok;
            return true;
        }

        Error.Value = problem;
        value = default!;
        return false;
    }
}
