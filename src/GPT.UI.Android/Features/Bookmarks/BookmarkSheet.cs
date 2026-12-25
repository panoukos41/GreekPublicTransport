using Goo;
using Goo.Widgets;
using GPT.Features.Bookmarks;
using GPT.UI.Android.Common;
using GPT.UI.Android.Shell;
using GPT.UI.Features.Bookmarks;
using Microsoft.Extensions.DependencyInjection;
using R3;

namespace GPT.UI.Android.Features.Bookmarks;

/// <summary>
/// A sheet to save a bookmark with the user's hint, change the hint of a saved one or remove it. Under the hint the
/// hints the page suggests, a tap puts one in the field to go on typing. Saving or removing closes it and calls
/// <c>onChange</c>.
/// </summary>
public sealed class BookmarkSheet : Cell
{
    private readonly BookmarkViewModel _viewModel;
    private readonly OverlayEntry _entry;
    private readonly Bookmark _offered;
    private readonly string[] _hints;
    private readonly Action _onChange;
    private readonly ElementHandle _field = new();
    private IDisposable? _updates;

    public BookmarkSheet(IServiceProvider services, OverlayEntry entry, BookmarkOffer offer, Action onChange)
    {
        _viewModel = ActivatorUtilities.CreateInstance<BookmarkViewModel>(services);
        _entry = entry;
        _offered = offer.Bookmark;
        _hints = offer.Hints;
        _onChange = onChange;
    }

    protected override void Mounted()
    {
        _updates = R3.Observable.Merge(
                _viewModel.IsSaved.AsUnitObservable(),
                _viewModel.ErrorMessage.AsUnitObservable())
            .Subscribe(_ => Post(static () => { }));

        Run(async ct => await _viewModel.Load(_offered, ct), latest: "load");
    }

    protected override void Unmounting()
    {
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    private void Save() => Run(async ct =>
    {
        if (!await _viewModel.Save(ct)) return;
        _entry.Close();
        _onChange();
    }, latest: "save");

    private void Remove() => Run(async ct =>
    {
        if (!await _viewModel.Remove(ct)) return;
        _entry.Close();
        _onChange();
    }, latest: "save");

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var muted = theme?.GetColor("muted-text") ?? default;
        var saved = _viewModel.IsSaved.Value;

        List<Blob> heading = [new Text { Content = _offered.Name, FontSize = 18, FontWeight = 600 }];
        if (_offered.Description is { Length: > 0 } description) heading.Add(new Text { Content = description, FontSize = 13, Color = muted });

        List<Blob> buttons = [];
        if (saved) buttons.Add(new ActionButton { Content = "Remove", Variant = ButtonVariant.Danger, OnClick = (Action)Remove });
        buttons.Add(new ActionButton { Content = saved ? "Save" : "Add bookmark", Variant = ButtonVariant.Primary, OnClick = (Action)Save });

        List<Blob> children =
        [
            new Column { Gap = 2, Children = heading },
            new Text { Content = "Hint", FontSize = 14, FontWeight = 600, Color = muted, Padding = Edges.Only(top: 8) },
            new TextEntry
            {
                Handle = _field,
                Height = 56,
                FontSize = 18,
                Padding = new Edges(0, 14),
                BorderRadius = AppTheme.ControlRadius,
                BackgroundColor = theme?.GetColor("canvas") ?? default,
                Placeholder = "eg: to work, towards the centre",
                AccessibilityName = "Hint",
                Value = _viewModel.Hint.Value ?? "",
                OnChange = (Action<string>)(text => _viewModel.Hint.Value = text),
                OnSubmit = (Action<string>)(_ => Save()),
            },
        ];
        if (_hints.Length > 0) children.Add(new Row { FlexWrap = FlexWrap.Wrap, Gap = 8, Padding = Edges.Only(top: 4), Children = [.. _hints.Select(hint => Suggestion(theme, hint))] });
        if (_viewModel.ErrorMessage.Value is not null)
        {
            children.Add(new Text { Content = "Could not save the bookmark", FontSize = 13, Color = muted });
        }
        children.Add(new Row { JustifyContent = JustifyContent.End, Gap = 8, Padding = Edges.Only(top: 8), Children = buttons });

        // The field keeps the keyboard while the sheet is open: a press elsewhere does not move the focus.
        return new Column
        {
            OnPointerDown = static e => { if (!e.IsFromInteractiveChild) e.PreventDefault(); },
            Padding = 20,
            Gap = 6,
            BorderRadius = 24,
            BorderWidth = 1,
            BorderColor = theme?.GetColor("border") ?? default,
            BackgroundColor = theme?.GetColor("panel") ?? default,
            Children = children,
        };
    }

    // A suggested hint: a tap puts it in the field, the cursor after it. It handles the press itself, so the field
    // keeps the focus and the keyboard.
    private Blob Suggestion(Theme? theme, string hint) => new Container
    {
        AccessibilityName = $"Hint: {hint}",
        MaxWidth = Length.Percent(100),
        Padding = new Edges(8, 14),
        BorderRadius = AppTheme.ControlRadius,
        BackgroundColor = theme?.GetColor("badge") ?? default,
        OnPointerDown = static e => e.PreventDefault(),
        OnPointerUp = _ =>
        {
            _viewModel.Hint.Value = hint;
            _field.SelectText(hint.Length, hint.Length);
            Rebuild();
        },
        Children = [new Text { Content = hint, FontSize = 14, TextWrap = TextWrap.NoWrap, TextTrimming = TextTrimming.Ellipsis }],
    };
}
