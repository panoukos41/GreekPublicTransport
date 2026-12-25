using Goo;

namespace GPT.UI.Android.Common;

/// <summary>
/// The action bar of a page, docked under its content: an icon, what the user chose (the label) and an arrow up, the
/// whole bar takes a tap.
/// </summary>
public static class PageAction
{
    /// <param name="name">What it does, for a screen reader (eg: "Pick the route").</param>
    public static Blob Of(Theme? theme, string icon, string name, string? label, Action onClick) => new Button
    {
        AccessibilityName = label is { Length: > 0 } ? $"{name}: {label}" : name,
        FlexDirection = FlexDirection.Row,
        AlignItems = AlignItems.Center,
        Gap = 12,
        Padding = new Edges(14, 16),
        BorderWidth = Edges.Only(top: 1),
        BorderColor = theme?.GetColor("border") ?? default,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = onClick,
        Children =
        [
            new Container { Color = theme?.GetColor("accent") ?? default, Children = [Icons.Icon(icon)] },
            new Text { Content = label ?? "", FontWeight = 500, FlexGrow = 1, FlexShrink = 1, TextWrap = TextWrap.NoWrap, TextTrimming = TextTrimming.Ellipsis },
            new Container { Color = theme?.GetColor("muted-text") ?? default, Children = [Icons.Icon(Icons.ExpandUp)] },
        ],
    };
}
