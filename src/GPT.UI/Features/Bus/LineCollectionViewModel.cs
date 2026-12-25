using GPT.Features.Bus;
using GPT.Features.Bus.Oasa;
using R3;

namespace GPT.UI.Features.Bus;

/// <summary>
/// The lines page: the master lines (the lines a passenger knows by number) with a search.
/// </summary>
public sealed class LineCollectionViewModel : ViewModelBase
{
    private readonly OasaBusProvider _repository;
    private readonly BindableReactiveProperty<MasterLine[]> _masters = new([]);

    public LineCollectionViewModel(OasaBusProvider repository, TimeProvider timeProvider)
    {
        _repository = repository;

        Items = _masters
            .CombineLatest(
                Search.Debounce(TimeSpan.FromMilliseconds(300), timeProvider).ObserveOnCurrentSynchronizationContext(),
                MasterLineFilter.Filter)
            .ToBindableReactiveProperty<MasterLine[]>([]);

        Retry = new ReactiveCommand<Unit>(async (_, ct) => await Load(ct));

        Disposables.Add(_masters);
        Disposables.Add(Search);
        Disposables.Add(Items);
        Disposables.Add(Loading);
        Disposables.Add(Retry);
    }

    public BindableReactiveProperty<string?> Search { get; } = new();

    /// <summary>
    /// The master lines that match the <see cref="Search"/>.
    /// </summary>
    public BindableReactiveProperty<MasterLine[]> Items { get; }

    public BindableReactiveProperty<bool> Loading { get; } = new();

    /// <summary>
    /// Loads the lines again, for when the first load failed.
    /// </summary>
    public ReactiveCommand<Unit> Retry { get; }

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
