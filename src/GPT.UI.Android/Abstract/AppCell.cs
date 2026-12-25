using Goo;

namespace GPT.UI.Android.Abstract;

/// <summary>
/// A <see cref="Cell"/> that runs the work of its view model off the UI thread, one piece at a time.
/// </summary>
public abstract class AppCell : Cell
{
    // One piece at a time, as on the UI thread: a view model never runs two of its calls at once.
    private readonly TaskScheduler _work = new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler;

    /// <summary>
    /// Runs <paramref name="work"/> like <see cref="Cell.Run"/>, off the UI thread with its awaits; it changes the
    /// cell through <see cref="Cell.Post"/>.
    /// </summary>
    protected void RunOnPool(Func<CancellationToken, Task> work, string? latest = null) => Run(ct =>
        Task.Factory.StartNew(() => work(ct), ct, TaskCreationOptions.DenyChildAttach, _work).Unwrap(), latest);
}
