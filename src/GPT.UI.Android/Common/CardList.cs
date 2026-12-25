using Goo;
using Goo.Widgets;

namespace GPT.UI.Android.Common;

/// <summary>
/// The list inside a card: only the rows on screen are built, each row is told apart by a line under it (none under
/// the last), the whole row takes a tap and darkens a little while pressed (when a tap does something). The rows fade
/// out at the edges of the list.
/// </summary>
public static class CardList
{
    /// <param name="items">The items, one row each.</param>
    /// <param name="key">The stable id of an item (never its index).</param>
    /// <param name="row">The content of the row of an item.</param>
    /// <param name="onTap">What a tap on a row does, nothing when <see langword="null"/>.</param>
    /// <param name="rowHeight">About how tall a row is, the list measures the real height of each row.</param>
    public static Blob Of<T>(
        Theme? theme,
        IReadOnlyList<T> items,
        Func<T, string> key,
        Func<T, Blob> row,
        Action<T>? onTap = null,
        double rowHeight = 58) where T : class
    {
        var border = theme?.GetColor("border") ?? default;
        var pressed = theme?.GetColor("pressed") ?? default;
        var last = items.Count > 0 ? items[^1] : null;

        return new VirtualRows<T>
        {
            Items = items,
            EstimatedItemHeight = rowHeight,
            ItemKey = key,
            ItemBuilder = item => new Button
            {
                // A button centres its content, a row takes the whole width.
                FlexDirection = FlexDirection.Column,
                AlignItems = AlignItems.Stretch,
                Padding = new Edges(12, 16),
                BorderWidth = ReferenceEquals(item, last) ? default : Edges.Only(bottom: 1),
                BorderColor = border,
                ActiveStyle = onTap is null ? null : new Style { BackgroundColor = pressed },
                TransitionDuration = AppTheme.Press,
                OnClick = onTap is null ? default : (Action)(() => onTap(item)),
                Children = [row(item)],
            },
            Style = new Style { FlexGrow = 1, MinHeight = 0, OverflowFade = Edges.Only(top: 16, bottom: 16) },
        };
    }

    /// <summary>
    /// Rows shaped like the rows of the list for while it loads.
    /// </summary>
    public static Blob Skeleton(Theme? theme, Func<int, Blob> row, int count = 12)
    {
        var border = theme?.GetColor("border") ?? default;
        var rows = new Blob[count];
        for (var i = 0; i < count; i++)
        {
            rows[i] = new Container
            {
                Padding = new Edges(12, 16),
                BorderWidth = i == count - 1 ? default : Edges.Only(bottom: 1),
                BorderColor = border,
                Children = [row(i)],
            };
        }

        return new Column { Children = rows };
    }

    /// <summary>
    /// A block of a skeleton row.
    /// </summary>
    public static Blob Block(Length width, double height = 14, double radius = 6) => new Skeleton
    {
        Variant = SkeletonVariant.Rectangle,
        Style = new Style { Width = width, Height = height, BorderRadius = radius },
    };
}
