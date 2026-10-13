using P41.Navigation;

namespace GPT.Bus;

/// <summary>
/// A ViewModel that represents a collection of lines.
/// </summary>
public class LineCollectionViewModel : ViewModelBase, IViewModelTitle
{
    private readonly SourceList<Line> _lines = new();

    public LineCollectionViewModel(IBusClient client, ICacheStorage storage)
    {
        // todo: In the future implement storage search so lines can be queried and there is no need for the key.
        GetLines = ReactiveCommand.CreateFromObservable<Void, Line[]>(_ =>
            client.GetLines().Store(storage),
            _lines.CountChanged.Select(c => c == 0));

        GetLines.Subscribe(lines =>
        {
            _lines.Clear();
            _lines.AddRange(lines);
        });

        var filter = this
            .WhenAnyValue(vm => vm.Search)
            .Throttle(TimeSpan.FromMilliseconds(300))
            .Select<string?, Func<Line, bool>>(static search => line =>
            {
                if (search is null) return true;
                if (line.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)) return true;
                return line.Description.ToString().Contains(search, StringComparison.CurrentCultureIgnoreCase);
            });

        Lines = _lines
            .Connect()
            .Filter(filter)
            // todo: Implement comparer for line names to sort by name properly eg: numbers.
            .Sort(SortExpressionComparer<Line>.Ascending(line => line.Name))
            .RefCount();

        GetLines.ThrownExceptions.Subscribe(ex =>
        {

        });

        this.WhenNavigatedTo((r, d) =>
        {
            GetLines.Invoke();
        });
    }

    public IObservable<string?> Title { get; } = Observable.Return("Home");

    [Reactive]
    public string? Search { get; set; }

    public ReactiveCommand<Void, Line[]> GetLines { get; }

    public IObservable<IChangeSet<Line>> Lines { get; }
}
