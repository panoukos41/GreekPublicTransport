using Goo;

namespace GPT.UI.Android.Common;

/// <summary>
/// A number (of a line, of a stop in its route) in a rounded badge tinted with the accent, it never wraps (eg: <c>106-126</c>).
/// </summary>
public static class LineBadge
{
    public const double MinWidth = 56;

    /// <param name="minWidth">The badge is at least this wide, so numbers of different length line up.</param>
    public static Blob Of(Theme? theme, string text, double minWidth = MinWidth, double fontSize = 16) => new Container
    {
        MinWidth = minWidth,
        FlexShrink = 0,
        Padding = new Edges(6, 8),
        BorderRadius = 10,
        AlignItems = AlignItems.Center,
        BackgroundColor = theme?.GetColor("badge") ?? default,
        Children = [new Text { Content = text, FontSize = fontSize, FontWeight = 700, TextWrap = TextWrap.NoWrap }],
    };
}
