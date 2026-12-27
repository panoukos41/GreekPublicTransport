using Goo;
using Goo.Widgets;
using GPT.Features.Bookmarks;
using GPT.UI.Features.Bus;
using GPT.UI.Android.Abstract;
using GPT.UI.Android.Common;
using GPT.UI.Android.Features.Bookmarks;
using GPT.UI.Android.Shell;
using Microsoft.Extensions.DependencyInjection;
using R3;
using static GPT.UI.Features.Bus.StopViewModel;

namespace GPT.UI.Android.Features.Bus;

/// <summary>
/// The page of a stop: one card with the street and when the arrivals were updated (tap it to ask again, a spinner
/// next to it while they are asked for again), then a
/// row per line number with its next buses (tap it to open the line at that route), or when its next trip leaves (a spinner while its timetable loads, a
/// dash when it has none). The arrivals update every 20 seconds while the page is shown, and at once when it is
/// shown again.
/// </summary>
public sealed class StopPage : AppCell, IPausable
{
    private static readonly TimeSpan UpdatePeriod = TimeSpan.FromSeconds(20);

    private readonly StopViewModel _viewModel;
    private readonly Navigator _navigator;
    private readonly ShellPage _page;
    private readonly string _id;
    private readonly string[] _hints;
    private IDisposable? _updates;
    private WindowTimer? _timer;

    /// <param name="hints">Suggested as the hint of its bookmark, eg: the line it was opened from; the first is filled in.</param>
    public StopPage(IServiceProvider services, Navigator navigator, ShellPage page, string id, string[] hints)
    {
        _viewModel = ActivatorUtilities.CreateInstance<StopViewModel>(services);
        _navigator = navigator;
        _page = page;
        _id = id;
        _hints = hints;
    }

    protected override void Mounted()
    {
        var viewModel = _viewModel;

        // Post brings the changes to the UI thread and rebuilds.
        _updates = Disposable.Combine(
            viewModel.Title.Where(static title => title is not null).Subscribe(title => Post(() => _page.Title = title!)),
            viewModel.Stop.Where(static stop => stop is not null).Subscribe(stop => Post(() => _page.Offer = new(new Bookmark
            {
                Id = _page.Location.ToString(),
                Name = stop!.Description.ToString(),
                Description = stop.Street,
                Hint = _hints.FirstOrDefault(),
            }, _hints))),
            R3.Observable.Merge(
                    viewModel.Stop.AsUnitObservable(),
                    viewModel.Routes.AsUnitObservable(),
                    viewModel.Updated.AsUnitObservable(),
                    viewModel.Loading.AsUnitObservable(),
                    viewModel.Refreshing.AsUnitObservable(),
                    viewModel.ErrorMessage.AsUnitObservable())
                .Subscribe(_ => Post(static () => { })));
    }

    /// <inheritdoc/>
    public void Start()
    {
        if (_timer is not null) return;

        // The first time the stop loads, with its arrivals.
        if (_viewModel.Stop.Value is null) RunOnPool(async ct => await _viewModel.Load(_id, ct), latest: "load");
        else Refresh();
        _timer = UpdateEvery();
    }

    /// <inheritdoc/>
    public void Pause()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private WindowTimer UpdateEvery() => Every(UpdatePeriod, () =>
    {
        Refresh();
        SkipRebuild();
    });

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    private void Refresh() => RunOnPool(async ct => await _viewModel.Refresh(ct), latest: "refresh");

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var border = theme?.GetColor("border") ?? default;

        return new Column
        {
            Height = Length.Percent(100),
            Children =
            [
                Header(theme),
                new Container { Height = 1, BackgroundColor = border },
                new Column { FlexGrow = 1, MinHeight = 0, Children = [Routes(theme)] },
            ],
        };
    }

    // The street and when the arrivals were updated, a tap asks for them again.
    private Blob Header(Theme? theme)
    {
        var muted = theme?.GetColor("muted-text") ?? default;
        var updated = _viewModel.Updated.Value is { } at ? $"Updated {at:HH:mm:ss}" : null;

        List<Blob> time = [];
        // Not on the first load: there is no time to show yet.
        if (updated is not null && _viewModel.Refreshing.Value) time.Add(new Spinner(14, "Refreshing the arrivals") { Key = "refreshing" });
        time.Add(new Text { Content = updated ?? "", FontSize = 13, Color = muted, TextWrap = TextWrap.NoWrap });

        return new Button
        {
            FlexDirection = FlexDirection.Row,
            JustifyContent = JustifyContent.SpaceBetween,
            AlignItems = AlignItems.Center,
            Gap = 12,
            Padding = new Edges(12, 16),
            ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
            TransitionDuration = AppTheme.Press,
            AccessibilityName = updated is null ? "Refresh the arrivals" : $"{updated}, refresh the arrivals",
            OnClick = (Action)Refresh,
            Children =
            [
                new Text { Content = _viewModel.Stop.Value?.Street ?? "", FontSize = 13, Color = muted, FlexShrink = 1 },
                new Row { Gap = 8, AlignItems = AlignItems.Center, Children = time },
            ],
        };
    }

    private Blob Routes(Theme? theme)
    {
        var routes = _viewModel.Routes.Value;

        if (routes.Length == 0 && _viewModel.Loading.Value)
        {
            return CardList.Skeleton(theme, static _ => new Row
            {
                Gap = 12,
                AlignItems = AlignItems.Center,
                Children = [CardList.Block(LineBadge.MinWidth, 32, 10), CardList.Block(Length.Percent(50))],
            });
        }

        if (routes.Length == 0 && _viewModel.ErrorMessage.Value is not null)
        {
            return new EmptyState
            {
                Title = _viewModel.Stop.Value is null ? "Could not load the stop" : "Could not load its lines",
                Description = "Check the connection and try again.",
                Action = new ActionButton
                {
                    Content = "Retry",
                    Variant = ButtonVariant.Primary,
                    OnClick = (Action)(() => RunOnPool(async ct => await _viewModel.Load(_id, ct), latest: "load")),
                },
            };
        }

        return CardList.Of(theme, routes, static route => route.Route.Id, route => Row(theme, route), OpenLine);
    }

    // The master line of the row at the route that calls here.
    private void OpenLine(StopRoute route) => RunOnPool(async ct =>
    {
        if (await _viewModel.LineOf(route, ct) is not { MasterLineCode: { } masterId } line) return;
        Post(() => _navigator.OpenMasterLine(masterId, $"{line.Name}: {line.Description}", line.Id, route.Route.Id));
    }, latest: "open");

    // A line: its number, where it goes, and when its next buses arrive, or when its next trip leaves.
    private static Blob Row(Theme? theme, StopRoute route)
    {
        var muted = theme?.GetColor("muted-text") ?? default;

        List<Blob> when = [];
        if (route.Next is { } next)
        {
            when.Add(new Text { Content = next, FontWeight = 700, Color = theme?.GetColor("accent") ?? default, TextWrap = TextWrap.NoWrap });
            if (route.Later is { } later) when.Add(new Text { Content = later, FontSize = 12, Color = muted, TextWrap = TextWrap.NoWrap });
        }
        else if (route.NextDeparture is { } departure)
        {
            when.Add(new Text { Content = departure, FontWeight = 600, TextWrap = TextWrap.NoWrap });
            when.Add(new Text { Content = route.DepartureDay, FontSize = 12, Color = muted, TextWrap = TextWrap.NoWrap });
        }
        else if (route.LoadingDeparture)
        {
            // No bus coming, its timetable may still have a trip.
            when.Add(new Spinner(18, "Loading the timetable") { Key = "loading" });
        }
        else
        {
            when.Add(new Text { Content = "–", Opacity = 0.4 });
        }

        return new Row
        {
            Gap = 12,
            AlignItems = AlignItems.Center,
            Children =
            [
                LineBadge.Of(theme, route.Name),
                new Text { Content = route.Description, FlexGrow = 1, FlexShrink = 1 },
                new Column { MinWidth = 64, FlexShrink = 0, AlignItems = AlignItems.End, Children = when },
            ],
        };
    }
}
