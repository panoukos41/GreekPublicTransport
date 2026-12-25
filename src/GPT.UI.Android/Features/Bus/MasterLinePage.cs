using Goo;
using Goo.Widgets;
using GPT.Features.Bookmarks;
using GPT.Features.Bus;
using GPT.UI.Features.Bus;
using GPT.UI.Android.Abstract;
using GPT.UI.Android.Common;
using GPT.UI.Android.Features.Bookmarks;
using GPT.UI.Android.Shell;
using Microsoft.Extensions.DependencyInjection;
using R3;
using static GPT.UI.Features.Bus.MasterLineViewModel;

namespace GPT.UI.Android.Features.Bus;

/// <summary>
/// The page of a master line: one card with two tabs, the stops of a route and the timetable that runs today (the
/// two trip lists next to each other, the next departure filled). A line without timetables shows only its stops,
/// with no tabs; swiping sideways switches the tab (the highlight and the content slide), the timetable opens at the
/// next departure in the middle. Its action bar under the content shows the route or the timetable shown and opens a
/// sheet to pick the line, the route or the timetable; it is hidden when there is nothing to pick.
/// </summary>
public sealed class MasterLinePage : AppCell
{
    private const int StopsSection = 0;
    private const int TimetableSection = 1;

    private readonly MasterLineViewModel _viewModel;
    private readonly Navigator _navigator;
    private readonly ShellPage _page;
    private readonly string _id;
    private readonly string? _lineId;
    private readonly string? _routeId;
    private IDisposable? _updates;
    private readonly PanGesture _swipe;
    private readonly ElementHandle _next = new();
    private readonly ElementHandle _timetableScroll = new();
    private readonly Anim<Point> _sectionOffset;
    private readonly Anim<double> _sectionOpacity;
    private int _section = StopsSection;
    private Timetable? _timetable;

    /// <param name="lineId">The line to show, else its main line.</param>
    /// <param name="routeId">The route of <paramref name="lineId"/> to show, else its first.</param>
    public MasterLinePage(IServiceProvider services, Navigator navigator, ShellPage page, string id, string? lineId = null, string? routeId = null)
    {
        _viewModel = ActivatorUtilities.CreateInstance<MasterLineViewModel>(services);
        _navigator = navigator;
        _page = page;
        _id = id;
        _lineId = lineId;
        _routeId = routeId;
        _swipe = new PanGesture(OnSwipe, PanAxis.Horizontal);
        _sectionOffset = Animate(new Point(0, 0));
        _sectionOpacity = Animate(1.0);
    }

    protected override void Mounted()
    {
        var viewModel = _viewModel;

        // Post brings the changes to the UI thread and rebuilds.
        _updates = Disposable.Combine(
            viewModel.Title.Where(static title => title is not null).Subscribe(title => Post(() => _page.Title = title!)),
            viewModel.Master.Where(static master => master is not null).Subscribe(master => Post(() => _page.Offer = new(BookmarkOf(master!), []))),
            // A new line shows the timetable that runs today, a line without timetables only its stops.
            viewModel.Today.Subscribe(today => Post(() => ShowTimetable(today))),
            viewModel.Timetables.Where(static timetables => timetables.Length == 0).Subscribe(_ => Post(() => _section = StopsSection)),
            R3.Observable.Merge(
                    viewModel.Stops.AsUnitObservable(),
                    viewModel.Loading.AsUnitObservable(),
                    viewModel.LoadingStops.AsUnitObservable(),
                    viewModel.ErrorMessage.AsUnitObservable(),
                    viewModel.Master.AsUnitObservable(),
                    viewModel.Routes.AsUnitObservable(),
                    viewModel.Route.AsUnitObservable())
                .Subscribe(_ => Post(static () => { })));

        RunOnPool(async ct => await viewModel.Load(_id, _lineId, _routeId, ct), latest: "load");
    }

    /// <summary>
    /// Shows the stops of <paramref name="routeId"/> of <paramref name="lineId"/>, eg: opened again from a stop.
    /// </summary>
    public void ShowRoute(string lineId, string routeId)
    {
        ShowSection(StopsSection);
        RunOnPool(_ => { _viewModel.ShowLine(lineId, routeId); return Task.CompletedTask; });
    }

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var border = theme?.GetColor("border") ?? default;

        List<Blob> children = [];
        if (_viewModel.Timetables.Value.Length > 0)
        {
            children.Add(Tabs(theme));
            children.Add(new Container { Height = 1, BackgroundColor = border });
        }
        var hasTimetable = _viewModel.Timetables.Value.Length > 0;
        children.Add(new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Gestures = hasTimetable ? [_swipe] : null,
            Animated = new AnimatedStyle { Translate = _sectionOffset, Opacity = _sectionOpacity },
            Children = [_section == TimetableSection ? Timetable(theme) : Stops(theme)],
        });
        if (Action(theme) is { } action) children.Add(action);

        return new Column
        {
            Height = Length.Percent(100),
            Children = children,
        };
    }

    // The route or the timetable shown, tap to pick another; none when there is nothing to pick.
    private Blob? Action(Theme? theme)
    {
        var stops = _section == StopsSection;
        var hasChoices = _viewModel.Master.Value?.Lines.Length > 1
            || (stops ? _viewModel.Routes.Value.Length > 1 : _viewModel.Timetables.Value.Length > 1);
        if (!hasChoices) return null;

        var label = stops ? _viewModel.Route.Value?.Description.ToString() : _timetable?.Days;
        return PageAction.Of(theme, Icons.Tune, stops ? "Pick the route" : "Pick the timetable", label, OpenSheet);
    }

    private Bookmark BookmarkOf(MasterLine master) => new()
    {
        Id = _page.Location.ToString(),
        Name = master.Name,
        Description = master.Description.ToString(),
    };

    // Many stops share a name: a stop opened here suggests the line and its route, or the number alone, as the hint
    // of its bookmark.
    private string[] StopHints() => _viewModel.Master.Value is { } master && _viewModel.Route.Value is { } route
        ? [$"{master.Name}: {route.Description}", master.Name]
        : [];

    // The lines, and the routes or the timetables, of the section shown.
    private void OpenSheet()
    {
        var viewModel = _viewModel;
        var groups = new List<PickGroup>();
        if (viewModel.Master.Value is { Lines.Length: > 1 } master)
        {
            groups.Add(new PickGroup("Lines", [.. master.Lines.Select(line =>
                new Choice($"line:{line.Id}", line.Description.ToString(), line.Id == viewModel.Line.Value?.Id))]));
        }
        groups.Add(_section == StopsSection
            ? new PickGroup("Routes", [.. viewModel.Routes.Value.Select(route =>
                new Choice($"route:{route.Id}", route.Description.ToString(), route.Id == viewModel.Route.Value?.Id))])
            : new PickGroup("Timetables", [.. viewModel.Timetables.Value.Select(timetable =>
                new Choice($"timetable:{timetable.Schedule.Id}", timetable.Days, timetable == _timetable))]));

        _navigator.Overlay.Show(entry => new PickSheet(entry, [.. groups], choice => Post(() => OnPicked(choice))));
    }

    private void OnPicked(Choice choice)
    {
        var separator = choice.Id.IndexOf(':');
        var (kind, id) = (choice.Id[..separator], choice.Id[(separator + 1)..]);
        switch (kind)
        {
            case "line": RunOnPool(_ => { _viewModel.ShowLine(id); return Task.CompletedTask; }); break;
            case "route": RunOnPool(_ => { _viewModel.ShowRoute(id); return Task.CompletedTask; }); break;
            case "timetable": ShowTimetable(_viewModel.Timetables.Value.FirstOrDefault(timetable => timetable.Schedule.Id == id)); break;
        }
    }

    private void ShowSection(int section)
    {
        if (section == _section) return;

        // The new section comes in from the side it was swiped from.
        var motion = Motion.Tween(AppTheme.Move, Easing.EaseOut);
        _sectionOffset.Play(new Point(section == TimetableSection ? 48 : -48, 0), new Point(0, 0), motion);
        _sectionOpacity.Play(0.0, 1.0, motion);
        _section = section;
        if (section == TimetableSection) ScrollToNext();
    }

    private void ShowTimetable(Timetable? timetable)
    {
        _timetable = timetable;
        if (_section == TimetableSection) ScrollToNext();
    }

    // Once the timetable is laid out, the next departure is scrolled to the middle of the list.
    private void ScrollToNext() => After(TimeSpan.FromMilliseconds(50), () =>
    {
        if (!_next.IsMounted) return;
        var view = _timetableScroll.BorderBox;
        var next = _next.BorderBox;
        var y = _timetableScroll.ScrollOffset.Y + (next.Y + next.Height / 2) - (view.Y + view.Height / 2);
        _timetableScroll.ScrollTo(null, Math.Clamp(y, 0, _timetableScroll.ScrollRange.Y));
        SkipRebuild();
    });

    // A swipe to the left shows the timetable, to the right the stops.
    private void OnSwipe(PanGestureEvent swipe)
    {
        if (swipe.Phase != GesturePhase.Completed || Math.Abs(swipe.Translation.X) < 48) return;

        var section = swipe.Translation.X < 0 ? TimetableSection : StopsSection;
        if (section == _section) return;

        ShowSection(section);
        Rebuild();
    }

    // The sections of the page, a highlight under the one shown slides to the other.
    private Blob Tabs(Theme? theme) => new Row
    {
        Padding = 8,
        Children =
        [
            new Row
            {
                FlexGrow = 1,
                Children =
                [
                    new Container
                    {
                        Key = "highlight",
                        Position = PositionType.Absolute,
                        Top = 0,
                        Bottom = 0,
                        Left = _section == StopsSection ? (Length)0 : Length.Percent(50),
                        Width = Length.Percent(50),
                        BorderRadius = AppTheme.ControlRadius,
                        BackgroundColor = theme?.GetColor("badge") ?? default,
                        LayoutTransition = new LayoutTransition(AppTheme.Move),
                    },
                    Tab(theme, "Stops", StopsSection),
                    Tab(theme, "Timetable", TimetableSection),
                ],
            },
        ],
    };

    private Blob Tab(Theme? theme, string label, int section) => new Button
    {
        FlexGrow = 1,
        FlexBasis = 0,
        Padding = new Edges(10, 16),
        BorderRadius = AppTheme.ControlRadius,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = (Action)(() => ShowSection(section)),
        Children = [new Text { Content = label, FontWeight = _section == section ? 600 : 400 }],
    };

    private Blob Stops(Theme? theme)
    {
        var stops = _viewModel.Stops.Value;

        // The line loads first, then the stops of its route: rows shaped like them until then.
        if (stops.Length == 0 && (_viewModel.Loading.Value || _viewModel.LoadingStops.Value))
        {
            return CardList.Skeleton(theme, static _ => new Row
            {
                Gap = 12,
                AlignItems = AlignItems.Center,
                Children = [CardList.Block(36, 26, 10), CardList.Block(Length.Percent(55))],
            });
        }

        if (stops.Length == 0 && _viewModel.ErrorMessage.Value is not null)
        {
            return new EmptyState
            {
                Title = _viewModel.Routes.Value.Length == 0 ? "Could not load the line" : "Could not load the stops",
                Description = "Check the connection and try again.",
                Action = new ActionButton
                {
                    Content = "Retry",
                    Variant = ButtonVariant.Primary,
                    OnClick = (Action)(() => RunOnPool(async ct => await _viewModel.Retry(_id, ct), latest: "load")),
                },
            };
        }

        var muted = theme?.GetColor("muted-text") ?? default;

        // A stop can be twice on a loop, its place in the route tells the two apart.
        return CardList.Of(theme, stops, static item => $"{item.Number}:{item.Stop.Id}", item => new Row
        {
            Gap = 12,
            AlignItems = AlignItems.Center,
            Children =
            [
                LineBadge.Of(theme, item.Number.ToString(), minWidth: 36, fontSize: 14),
                new Column
                {
                    FlexGrow = 1,
                    FlexShrink = 1,
                    Gap = 2,
                    Children = item.Street is { } street
                        ? [new Text { Content = item.Name }, new Text { Content = street, FontSize = 12, Color = muted }]
                        : [new Text { Content = item.Name }],
                },
                new Container { Opacity = 0.5, Children = [Icons.Icon(Icons.Chevron, 16)] },
            ],
        }, item => _navigator.OpenStop(item.Stop, StopHints()));
    }

    private Blob Timetable(Theme? theme)
    {
        var border = theme?.GetColor("border") ?? default;

        if (_timetable is not { } timetable)
        {
            // While the schedules load: two columns of times.
            return new Row
            {
                Children =
                [
                    new Column { FlexGrow = 1, FlexBasis = 0, Children = [TimesSkeleton(theme)] },
                    new Container { Width = 1, BackgroundColor = border },
                    new Column { FlexGrow = 1, FlexBasis = 0, Children = [TimesSkeleton(theme)] },
                ],
            };
        }

        // A list with no trips is not shown, the other one then takes the whole width.
        List<Blob> lists = [];
        // The next departure of the first list is the one brought into view.
        if (timetable.Departures.Length > 0) lists.Add(Times(theme, "From the start", timetable.Departures, _next));
        if (timetable.Departures.Length > 0 && timetable.Returns.Length > 0) lists.Add(new Container { Width = 1, BackgroundColor = border });
        if (timetable.Returns.Length > 0) lists.Add(Times(theme, "From the terminal", timetable.Returns, timetable.Departures.Length > 0 ? null : _next));

        List<Blob> content = [new Row { AlignItems = AlignItems.Stretch, Children = lists }];
        if (timetable.Notes.Length > 0)
        {
            var muted = theme?.GetColor("muted-text") ?? default;
            content.Add(new Column
            {
                Padding = new Edges(8, 16),
                Gap = 4,
                Children = [.. timetable.Notes.Select(note => (Blob)new Text { Content = $"* {note}", FontSize = 12, Color = muted })],
            });
        }

        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            OverflowY = Overflow.Scroll,
            OverflowFade = Edges.Only(top: 16, bottom: 16),
            Handle = _timetableScroll,
            Children = content,
        };
    }

    private static Blob Times(Theme? theme, string title, TimeItem[] times, ElementHandle? next)
    {
        var border = theme?.GetColor("border") ?? default;
        var badge = theme?.GetColor("badge") ?? default;
        var rows = new Blob[times.Length + 1];

        rows[0] = new Text
        {
            Content = title,
            FontSize = 14,
            FontWeight = 600,
            Opacity = 0.7,
            Padding = Edges.Only(top: 12, right: 16, bottom: 4, left: 16),
        };
        for (var i = 0; i < times.Length; i++)
        {
            var time = times[i];
            rows[i + 1] = new Row
            {
                Padding = new Edges(12, 16),
                AlignItems = AlignItems.Center,
                BorderWidth = i == times.Length - 1 ? default : Edges.Only(bottom: 1),
                BorderColor = border,
                BackgroundColor = time.IsNext ? badge : default,
                Handle = time.IsNext ? next : null,
                Children = time.IsNext
                    ? [new Text { Content = time.Display, FontWeight = 700, FlexGrow = 1 }, new Text { Content = "next", FontSize = 12 }]
                    : [new Text { Content = time.Display, FlexGrow = 1 }],
            };
        }

        return new Column { FlexGrow = 1, FlexBasis = 0, Children = rows };
    }

    private static Blob TimesSkeleton(Theme? theme) =>
        CardList.Skeleton(theme, static _ => CardList.Block(48), count: 10);
}
