using Goo;
using Goo.Widgets;
using GPT.Features.Bus;
using GPT.UI.Features.Bus;
using GPT.UI.Android.Abstract;
using GPT.UI.Android.Common;
using GPT.UI.Android.Shell;
using Microsoft.Extensions.DependencyInjection;
using R3;

namespace GPT.UI.Android.Features.Bus;

/// <summary>
/// The lines page: the master lines in one card, skeleton rows while they load and a retry when they could not.
/// </summary>
public sealed class LineCollectionPage : AppCell
{
    private readonly LineCollectionViewModel _viewModel;
    private readonly Navigator _navigator;
    private IDisposable? _updates;
    private MasterLine[] _lines = [];
    private bool _loaded;

    public LineCollectionPage(IServiceProvider services, Navigator navigator)
    {
        _navigator = navigator;
        _viewModel = ActivatorUtilities.CreateInstance<LineCollectionViewModel>(services);
    }

    protected override void Mounted()
    {
        // Post brings the changes to the UI thread and rebuilds.
        _updates = Disposable.Combine(
            _viewModel.Items.Subscribe(items => Post(() => _lines = items)),
            _viewModel.Loading.Subscribe(_ => Post(static () => { })));

        Load();
    }

    private void Load() => RunOnPool(async ct =>
    {
        await _viewModel.Load(ct);
        Post(() => _loaded = true);
    }, latest: "load");

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    protected override Blob Build()
    {
        var theme = Theme.Read();

        Blob content = (_lines.Length, _loaded && !_viewModel.Loading.Value) switch
        {
            (0, false) => CardList.Skeleton(theme, static _ => new Row
            {
                Gap = 12,
                AlignItems = AlignItems.Center,
                Children = [CardList.Block(LineBadge.MinWidth, 32, 10), CardList.Block(Length.Percent(60))],
            }),
            (0, true) => new EmptyState
            {
                Title = "Could not load the lines",
                Description = "Check the connection and try again.",
                Action = new ActionButton { Content = "Retry", Variant = ButtonVariant.Primary, OnClick = (Action)Load },
            },
            _ => CardList.Of(theme, _lines, static master => master.Id, master => MasterLineRow.Of(theme, master), _navigator.OpenMasterLine),
        };

        return new Column
        {
            Height = Length.Percent(100),
            Children = [content],
        };
    }
}
