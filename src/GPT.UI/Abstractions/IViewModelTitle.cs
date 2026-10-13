namespace GPT.Abstractions;

public interface IViewModelTitle
{
    IObservable<string?> Title { get; }
}