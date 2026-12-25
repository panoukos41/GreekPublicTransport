using Goo;
using GPT.Primitives;
using GPT.Features.Bus;
using GPT.UI.Features.Bus;
using GPT.UI.Android.Abstract;
using GPT.UI.Android.Common;
using GPT.UI.Android.Features.Bus;
using Microsoft.Extensions.DependencyInjection;
using R3;

namespace GPT.UI.Android.Shell;

/// <summary>
/// Search from every page, a sheet in the <see cref="Overlay"/>: the results on top, and at the bottom within thumb
/// reach a back button and the text field, which takes the keyboard when the sheet opens. A picked result (or the
/// first one, on Enter) closes it and opens the master line.
/// </summary>
public sealed class SearchSheet : AppCell
{
    private readonly SearchViewModel _viewModel;
    private readonly OverlayEntry _entry;
    private readonly Navigator _navigator;
    private readonly ElementHandle _field = new();
    private IDisposable? _updates;

    /// <param name="context">Where the user searches from.</param>
    public SearchSheet(IServiceProvider services, OverlayEntry entry, Navigator navigator, Location context)
    {
        _viewModel = ActivatorUtilities.CreateInstance<SearchViewModel>(services);
        _viewModel.Context.Value = context;
        _entry = entry;
        _navigator = navigator;
    }

    protected override void Mounted()
    {
        _updates = R3.Observable.Merge(
                _viewModel.Results.AsUnitObservable(),
                _viewModel.Loading.AsUnitObservable(),
                _viewModel.ErrorMessage.AsUnitObservable())
            .Subscribe(_ => Post(static () => { }));

        RunOnPool(async ct => await _viewModel.Load(ct), latest: "load");

        // The field takes the keyboard once it is laid out.
        _field.Focus();
    }

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    private void Open(MasterLine master)
    {
        _entry.Close();
        _navigator.OpenMasterLine(master);
    }

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var border = theme?.GetColor("border") ?? default;
        var muted = theme?.GetColor("muted-text") ?? default;

        // As tall as the room left: its top stays put when the keyboard closes, so a tapped result does not move away.
        return new Column
        {
            Height = Length.Vh(100),
            BorderRadius = 24,
            BorderWidth = 1,
            BorderColor = border,
            BackgroundColor = theme?.GetColor("panel") ?? default,
            Overflow = Overflow.Hidden,
            Children =
            [
                new Column
                {
                    Padding = Edges.Only(top: 16, right: 20, bottom: 8, left: 20),
                    Gap = 2,
                    Children =
                    [
                        new Text { Content = "Search", FontSize = 18, FontWeight = 600 },
                        new Text { Content = $"in {_viewModel.Context.Value}", FontSize = 12, Color = muted },
                    ],
                },
                new Column { FlexGrow = 1, MinHeight = 0, Children = [Results(theme)] },
                new Container { Height = 1, BackgroundColor = border },
                Field(theme),
            ],
        };
    }

    private Blob Results(Theme? theme)
    {
        var results = _viewModel.Results.Value;

        if (results.Length == 0 && _viewModel.Loading.Value)
        {
            return CardList.Skeleton(theme, static _ => new Row
            {
                Gap = 12,
                AlignItems = AlignItems.Center,
                Children = [CardList.Block(LineBadge.MinWidth, 32, 10), CardList.Block(Length.Percent(60))],
            }, count: 8);
        }

        if (results.Length == 0)
        {
            var text = _viewModel.ErrorMessage.Value is not null ? "Could not load the lines" : "No line matches";
            return new Text { Content = text, Padding = 20, Color = theme?.GetColor("muted-text") ?? default };
        }

        return CardList.Of(theme, results, static master => master.Id, master => MasterLineRow.Of(theme, master), Open);
    }

    // The back button and the text field, at the bottom within thumb reach.
    private Blob Field(Theme? theme) => new Row
    {
        Padding = new Edges(8, 12),
        Gap = 8,
        AlignItems = AlignItems.Center,
        Children =
        [
            new Button
            {
                AccessibilityName = "Close the search",
                Width = 44,
                Height = 44,
                BorderRadius = AppTheme.ControlRadius,
                Color = theme?.GetColor("accent") ?? default,
                ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
                TransitionDuration = AppTheme.Press,
                OnClick = (Action)_entry.Close,
                Children = [Icons.Icon(Icons.Back)],
            },
            new TextEntry
            {
                Handle = _field,
                FlexGrow = 1,
                Height = 44,
                Padding = new Edges(0, 12),
                BorderRadius = AppTheme.ControlRadius,
                BackgroundColor = theme?.GetColor("canvas") ?? default,
                Placeholder = "Search by number or name",
                AccessibilityName = "Search by number or name",
                Value = _viewModel.Query.Value ?? "",
                OnChange = (Action<string>)(text => _viewModel.Query.Value = text),
                OnSubmit = (Action<string>)(_ =>
                {
                    if (_viewModel.Results.Value is [var first, ..]) Open(first);
                }),
            },
        ],
    };
}
