using Goo;
using Goo.Widgets;
using GPT.Primitives;
using GPT.Features.Bookmarks;
using GPT.UI.Android.Common;
using GPT.UI.Android.Shell;
using GPT.UI.Features.Bookmarks;
using Microsoft.Extensions.DependencyInjection;
using R3;

namespace GPT.UI.Android.Features.Bookmarks;

/// <summary>
/// The bookmarks in a dialog over the page shown: its title, the bookmarks in the user's order starting a third of
/// the way down (within thumb reach), Edit/Done and Close at the bottom. A tap closes it and opens the line or the
/// stop; in edit mode a row moves up or down or is removed, and a tap edits its hint. A change calls
/// <c>onChange</c>.
/// </summary>
public sealed class BookmarksDialog : Cell
{
    private readonly IServiceProvider _services;
    private readonly BookmarkCollectionViewModel _viewModel;
    private readonly OverlayEntry _entry;
    private readonly Navigator _navigator;
    private readonly Action _onChange;
    private IDisposable? _updates;
    private bool _editing;

    public BookmarksDialog(IServiceProvider services, OverlayEntry entry, Navigator navigator, Action onChange)
    {
        _services = services;
        _viewModel = ActivatorUtilities.CreateInstance<BookmarkCollectionViewModel>(services);
        _entry = entry;
        _navigator = navigator;
        _onChange = onChange;
    }

    protected override void Mounted()
    {
        _updates = R3.Observable.Merge(
                _viewModel.Bookmarks.AsUnitObservable(),
                _viewModel.ErrorMessage.AsUnitObservable())
            .Subscribe(_ => Post(static () => { }));

        Load();
    }

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    private void Load() => Run(async ct => await _viewModel.Load(ct), latest: "load");

    private void Open(Bookmark bookmark)
    {
        _entry.Close();
        if (bookmark.Location is not { } location) return;

        var title = location is Location.Oasa.Lines ? $"{bookmark.Name}: {bookmark.Description}" : bookmark.Name;
        _navigator.Open(location, title);
    }

    private void Edit(Bookmark bookmark) => _navigator.Overlay.Show(entry => new BookmarkSheet(_services, entry, new BookmarkOffer(bookmark, []), () =>
    {
        Load();
        _onChange();
    }));

    private void Move(Bookmark bookmark, int by) => Run(async ct => await _viewModel.Move(bookmark, by, ct));

    private void Remove(Bookmark bookmark) => Run(async ct =>
    {
        await _viewModel.Remove(bookmark, ct);
        _onChange();
    });

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var border = theme?.GetColor("border") ?? default;

        return new Column
        {
            Height = Length.Vh(100),
            Margin = new Edges(24, 8),
            BorderRadius = 24,
            BorderWidth = 1,
            BorderColor = border,
            BackgroundColor = theme?.GetColor("panel") ?? default,
            Overflow = Overflow.Hidden,
            Children =
            [
                new Text { Content = "Bookmarks", FontSize = 20, FontWeight = 600, Padding = new Edges(16, 20) },
                new Column { FlexGrow = 1, MinHeight = 0, Children = [List(theme)] },
                new Container { Height = 1, BackgroundColor = border },
                new Row
                {
                    Padding = new Edges(8, 12),
                    JustifyContent = JustifyContent.SpaceBetween,
                    Children =
                    [
                        _viewModel.Bookmarks.Value.Length > 0 || _editing
                            ? new ActionButton { Content = _editing ? "Done" : "Edit", Variant = ButtonVariant.Ghost, OnClick = (Action)(() => _editing = !_editing) }
                            : new Container(),
                        new ActionButton { Content = "Close", Variant = ButtonVariant.Ghost, OnClick = (Action)_entry.Close },
                    ],
                },
            ],
        };
    }

    private Blob List(Theme? theme)
    {
        var bookmarks = _viewModel.Bookmarks.Value;

        if (bookmarks.Length == 0)
        {
            return new EmptyState
            {
                Title = _viewModel.ErrorMessage.Value is null ? "No bookmarks yet" : "Could not load the bookmarks",
                Description = _viewModel.ErrorMessage.Value is null
                    ? "Open a line or a stop and tap the bookmark at the top to keep it here."
                    : "Try again.",
            };
        }

        // Few rows, so all are built; the space above them scrolls away.
        var border = theme?.GetColor("border") ?? default;
        var rows = new List<Blob> { new Container { Height = Length.Vh(25), FlexShrink = 0 } };
        for (var i = 0; i < bookmarks.Length; i++)
        {
            var bookmark = bookmarks[i];
            rows.Add(new Button
            {
                Key = bookmark.Id,
                FlexDirection = FlexDirection.Row,
                AlignItems = AlignItems.Center,
                Gap = 12,
                Padding = new Edges(12, 16),
                BorderWidth = i == bookmarks.Length - 1 ? default : Edges.Only(bottom: 1),
                BorderColor = border,
                ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
                TransitionDuration = AppTheme.Press,
                OnClick = (Action)(() => { if (_editing) Edit(bookmark); else Open(bookmark); }),
                Children = _editing
                    ? [.. Row(theme, bookmark), .. EditButtons(theme, bookmark, first: i == 0, last: i == bookmarks.Length - 1)]
                    : Row(theme, bookmark),
            });
        }

        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            OverflowY = Overflow.Scroll,
            OverflowFade = Edges.Only(top: 16, bottom: 16),
            Children = rows,
        };
    }

    // A line: its number and description; a stop: a pin and its name; under them the hint, else the street.
    private static Blob[] Row(Theme? theme, Bookmark bookmark)
    {
        var muted = theme?.GetColor("muted-text") ?? default;
        var line = bookmark.Location is Location.Oasa.Lines;
        var title = line ? bookmark.Description ?? "" : bookmark.Name;
        var subtitle = bookmark.Hint ?? (line ? null : bookmark.Description);

        Blob lead = line
            ? LineBadge.Of(theme, bookmark.Name)
            : new Container
            {
                MinWidth = LineBadge.MinWidth,
                AlignItems = AlignItems.Center,
                Color = theme?.GetColor("accent") ?? default,
                Children = [Icons.Icon(Icons.Place)],
            };

        return
        [
            lead,
            new Column
            {
                FlexGrow = 1,
                FlexShrink = 1,
                Gap = 2,
                Children = subtitle is { Length: > 0 }
                    ? [new Text { Content = title }, new Text { Content = subtitle, FontSize = 12, Color = muted }]
                    : [new Text { Content = title }],
            },
        ];
    }

    private Blob[] EditButtons(Theme? theme, Bookmark bookmark, bool first, bool last) =>
    [
        IconButton(theme, Icons.Up, "Move up", () => Move(bookmark, -1), disabled: first),
        IconButton(theme, Icons.Down, "Move down", () => Move(bookmark, 1), disabled: last),
        IconButton(theme, Icons.Delete, "Remove", () => Remove(bookmark)),
    ];

    private static Blob IconButton(Theme? theme, string icon, string name, Action onClick, bool disabled = false) => new Button
    {
        AccessibilityName = name,
        Width = 40,
        Height = 40,
        BorderRadius = AppTheme.ControlRadius,
        Color = theme?.GetColor("accent") ?? default,
        Opacity = disabled ? 0.4 : 1,
        Disabled = disabled,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = onClick,
        Children = [Icons.Icon(icon, 20)],
    };
}
