using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using R3;

namespace GPT.UI.Features.Bus;

/// <summary>
/// Finds master lines by number or name.
/// </summary>
public sealed class SearchViewModel : ViewModelBase
{
    private readonly OasaBusProvider _repository;
    private readonly BindableReactiveProperty<MasterLine[]> _masters = new([]);

    public SearchViewModel(OasaBusProvider repository, TimeProvider timeProvider)
    {
        _repository = repository;

        Results = _masters
            .CombineLatest(
                Query.Debounce(TimeSpan.FromMilliseconds(250), timeProvider).ObserveOnCurrentSynchronizationContext(),
                MasterLineFilter.Filter)
            .ToBindableReactiveProperty<MasterLine[]>([]);

        Disposables.Add(_masters);
        Disposables.Add(Query);
        Disposables.Add(Context);
        Disposables.Add(Results);
        Disposables.Add(Loading);
    }

    public BindableReactiveProperty<string?> Query { get; } = new();

    /// <summary>
    /// Where the user searches from, so the results can fit it.
    /// </summary>
    public BindableReactiveProperty<Location?> Context { get; } = new();

    /// <summary>
    /// The master lines that match the <see cref="Query"/>, all of them when it is empty.
    /// </summary>
    public BindableReactiveProperty<MasterLine[]> Results { get; }

    public BindableReactiveProperty<bool> Loading { get; } = new();

    /// <summary>
    /// Loads the master lines to search in, once.
    /// </summary>
    public async ValueTask Load(CancellationToken ct = default)
    {
        if (Loading.Value || _masters.Value.Length > 0) return;

        Loading.Value = true;
        try
        {
            if (TryGet(await _repository.GetMasterLines(ct), out var masters))
            {
                _masters.Value = masters;
            }
        }
        finally
        {
            Loading.Value = false;
        }
    }
}
