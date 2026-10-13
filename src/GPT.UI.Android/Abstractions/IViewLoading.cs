namespace GPT.Abstractions;

public interface IViewIsLoading
{
    IObservable<bool> IsLoading { get; }

    public void Deconstruct(out IObservable<bool> isLoading)
    {
        isLoading = IsLoading;
    }
}
