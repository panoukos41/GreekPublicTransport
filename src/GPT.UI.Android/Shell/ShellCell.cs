using Goo;
using GPT.Features.Bookmarks;
using GPT.UI.Android.Common;
using GPT.UI.Android.Features.Bookmarks;
using Microsoft.Extensions.DependencyInjection;

namespace GPT.UI.Android.Shell;

/// <summary>
/// The shell: one card with a top bar (back, the title of the page shown, its bookmark once it offers one, settings) over the pages of the
/// <see cref="Navigator"/>, and a bottom bar card with three equal buttons (OASA, search, bookmarks) within thumb reach. The views of the
/// <see cref="Overlay"/> go on top of everything.
/// </summary>
public sealed class ShellCell : Cell
{
    private readonly IServiceProvider _services;
    private readonly BookmarkStorage _bookmarks;
    private readonly State<HashSet<string>> _saved = new([]);

    public ShellCell(IServiceProvider services)
    {
        _services = services;
        _bookmarks = services.GetRequiredService<BookmarkStorage>();
        Overlay = new Overlay();
        Navigator = new Navigator(services, Overlay);
    }

    public Navigator Navigator { get; }

    public Overlay Overlay { get; }

    /// <summary>
    /// The back of the phone: closes the view on top of the overlay, else the page shown; false when there is
    /// nothing to go back to.
    /// </summary>
    public bool Back() => Overlay.CloseTop() || Navigator.Back();

    protected override void Mounted() => LoadSaved();

    // The ids of the saved bookmarks, so the top bar shows whether the page shown is one.
    private void LoadSaved() => Run(async ct =>
    {
        if ((await _bookmarks.List(ct)).IsOk(out var bookmarks)) _saved.Value = [.. bookmarks.Select(static bookmark => bookmark.Id)];
    }, latest: "bookmarks");

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var stack = Navigator.Stack;
        var insets = Insets();

        // Every page of the stack and every kept page stays mounted, one over the other; only the top one is shown. The
        // others keep their size (Display.None takes it): a list with no width forgets where it was scrolled. A new
        // page slides in from the right.
        var shown = Navigator.Shown;
        var pages = new List<Blob>(stack.Count + Navigator.Kept.Count);
        foreach (var page in stack.Concat(Navigator.Kept).Distinct())
        {
            var from = new Point(page == stack[0] ? 0 : 48, 0);
            pages.Add(new Column
            {
                Key = page.Key,
                Position = PositionType.Absolute,
                Inset = 0,
                Visibility = page == shown ? Visibility.Visible : Visibility.Hidden,
                Children = [Mount(() => new Entrance(page.Create, from, mounted: () => Navigator.Mounted(page)), page.Key)],
            });
        }

        return new Column
        {
            Width = Length.Percent(100),
            Height = Length.Percent(100),
            Padding = Around(insets, 12),
            Gap = 12,
            BackgroundColor = theme?.GetColor("canvas") ?? default,
            Children =
            [
                // The top bar and the page shown are one card, a line between them.
                new Column
                {
                    FlexGrow = 1,
                    MinHeight = 0,
                    BorderRadius = AppTheme.CardRadius,
                    BorderWidth = 1,
                    BorderColor = theme?.GetColor("border") ?? default,
                    BackgroundColor = theme?.GetColor("panel") ?? default,
                    Overflow = Overflow.Hidden,
                    Children =
                    [
                        TopBar(theme),
                        new Container { Height = 1, BackgroundColor = theme?.GetColor("border") ?? default },
                        new Column { FlexGrow = 1, MinHeight = 0, Children = pages },
                    ],
                },
                BottomBar(theme),
                .. Overlays(theme, insets),
            ],
        };
    }

    // Goo draws edge to edge: the system bars, cutouts and keyboard are kept clear here (the keyboard is under the
    // bottom bar, so it counts only when it is taller).
    private Edges Insets()
    {
        var safe = Host.SafeAreaInsets;
        var keyboard = Host.KeyboardInsets.Bottom.Magnitude;
        return new Edges(
            safe.Top.Magnitude,
            safe.Right.Magnitude,
            Math.Max(safe.Bottom.Magnitude, keyboard),
            safe.Left.Magnitude);
    }

    private static Edges Around(Edges insets, double space) => new(
        insets.Top.Magnitude + space,
        insets.Right.Magnitude + space,
        insets.Bottom.Magnitude + space,
        insets.Left.Magnitude + space);

    // Each view of the overlay rises over a dimmed and blurred scrim, a tap outside it closes it.
    private IEnumerable<Blob> Overlays(Theme? theme, Edges insets)
    {
        var scrim = Color.Hex(0x000000, 0.45);
        foreach (var entry in Overlay.Entries)
        {
            yield return new Portal
            {
                Key = entry.Key,
                Width = Length.Percent(100),
                Height = Length.Percent(100),
                Scrim = scrim,
                BackdropBlur = 6,
                Padding = Around(insets, 8),
                FlexDirection = FlexDirection.Column,
                JustifyContent = JustifyContent.End,
                AlignItems = AlignItems.Stretch,
                FocusScope = new FocusScopeOptions(modal: true),
                // While a portal is open Goo takes the back of the phone and dismisses it as Escape.
                OnDismiss = (Action<PopupDismissReason>)(reason =>
                {
                    if (reason is PopupDismissReason.OutsideInteraction or PopupDismissReason.Escape) entry.Close();
                }),
                Children = [Mount(() => new Entrance(entry.Create, new Point(0, 96), fill: false), entry.Key)],
            };
        }
    }

    private Blob TopBar(Theme? theme) => new Row
    {
        Height = 56,
        Padding = Edges.Horizontal(4),
        Gap = 4,
        AlignItems = AlignItems.Center,
        Children =
        [
            IconButton(theme, Icons.Back, "Back", () => Navigator.Back(), disabled: !Navigator.CanGoBack),
            new Text
            {
                Content = Navigator.Shown.Title,
                FontSize = 20,
                FlexGrow = 1,
                FlexShrink = 1,
                TextWrap = TextWrap.NoWrap,
                TextTrimming = TextTrimming.Ellipsis,
            },
            .. Navigator.Shown.Offer is { } offer ? [BookmarkButton(theme, offer)] : Array.Empty<Blob>(),
            IconButton(theme, Icons.Settings, "Settings", Navigator.OpenSettings),
        ],
    };

    // Filled when the page shown is saved.
    private Blob BookmarkButton(Theme? theme, BookmarkOffer offer)
    {
        var saved = _saved.Value.Contains(offer.Bookmark.Id);
        return IconButton(theme, saved ? Icons.Bookmarks : Icons.BookmarkBorder, saved ? "Edit the bookmark" : "Add a bookmark",
            () => Overlay.Show(entry => new BookmarkSheet(_services, entry, offer, LoadSaved)));
    }

    // OASA is the provider's tab: its page is the root, it stays selected on every page opened from it, and a tap
    // always opens the lines.
    private Blob BottomBar(Theme? theme) => new Row
    {
        Height = 64,
        Padding = 6,
        Gap = 6,
        BorderRadius = AppTheme.CardRadius,
        BackgroundColor = theme?.GetColor("panel") ?? default,
        Children =
        [
            Tab(theme, Icons.Lines, "OASA", Navigator.OpenLines, selected: true),
            Tab(theme, Icons.Search, "Search", OpenSearch),
            Tab(theme, Icons.Bookmarks, "Bookmarks", () => Overlay.Show(entry => new BookmarksDialog(_services, entry, Navigator, LoadSaved))),
        ],
    };

    // An icon says nothing to a screen reader, the name does.
    // Search where the user is: the location of the page shown is its context.
    private void OpenSearch()
    {
        var context = Navigator.Shown.Location;
        Overlay.Show(entry => new SearchSheet(_services, entry, Navigator, context));
    }

    private static Blob IconButton(Theme? theme, string icon, string name, Action onClick, bool disabled = false) => new Button
    {
        AccessibilityName = name,
        Width = 44,
        Height = 44,
        BorderRadius = AppTheme.ControlRadius,
        Color = theme?.GetColor("accent") ?? default,
        Opacity = disabled ? 0.4 : 1,
        Disabled = disabled,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = onClick,
        Children = [Icons.Icon(icon)],
    };

    private static Blob Tab(Theme? theme, string icon, string label, Action onClick, bool selected = false) => new Button
    {
        FlexGrow = 1,
        FlexBasis = 0,
        FlexDirection = FlexDirection.Column,
        Gap = 2,
        BorderRadius = AppTheme.ControlRadius,
        Color = theme?.GetColor("accent") ?? default,
        BackgroundColor = selected ? theme?.GetColor("active") ?? default : default,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = onClick,
        Children =
        [
            Icons.Icon(icon, 22),
            new Text { Content = label, FontSize = 12 },
        ],
    };
}
