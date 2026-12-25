using Goo;
using GPT.UI.Android.Shell;

namespace GPT.UI.Android.Common;

/// <summary>
/// An option to pick, <paramref name="Selected"/> when it is the one picked now.
/// </summary>
public sealed record Choice(string Id, string Label, bool Selected = false);

/// <summary>
/// A named group of options, eg: the lines or the routes of a master line.
/// </summary>
public sealed record PickGroup(string Name, Choice[] Choices);

/// <summary>
/// A sheet at the bottom with named groups of options to pick one, the picked one filled and checked. Picking one
/// closes the sheet.
/// </summary>
public sealed class PickSheet(OverlayEntry entry, PickGroup[] groups, Action<Choice> onPick) : Cell
{
    protected override Blob Build()
    {
        var theme = Theme.Read();
        var muted = theme?.GetColor("muted-text") ?? default;

        var children = new List<Blob>();
        foreach (var group in groups)
        {
            children.Add(new Text
            {
                Content = group.Name,
                FontSize = 14,
                FontWeight = 600,
                Color = muted,
                Padding = Edges.Only(top: 8, left: 4, bottom: 6),
            });
            foreach (var choice in group.Choices)
            {
                children.Add(Option(theme, choice));
            }
        }

        return new Column
        {
            MaxHeight = Length.Vh(70),
            Padding = Edges.Only(top: 12, right: 12, bottom: 12, left: 12),
            BorderRadius = 24,
            BorderWidth = 1,
            BorderColor = theme?.GetColor("border") ?? default,
            BackgroundColor = theme?.GetColor("panel") ?? default,
            OverflowY = Overflow.Scroll,
            OverflowFade = Edges.Only(top: 16, bottom: 16),
            Gap = 6,
            Children = children,
        };
    }

    private Blob Option(Theme? theme, Choice choice) => new Button
    {
        FlexDirection = FlexDirection.Row,
        JustifyContent = JustifyContent.Start,
        AlignItems = AlignItems.Center,
        Gap = 12,
        Padding = new Edges(12, 14),
        BorderRadius = AppTheme.ControlRadius,
        BackgroundColor = choice.Selected ? theme?.GetColor("badge") ?? default : default,
        ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
        TransitionDuration = AppTheme.Press,
        OnClick = (Action)(() =>
        {
            entry.Close();
            onPick(choice);
        }),
        Children = choice.Selected
            ? [Label(choice), new Container { Color = theme?.GetColor("accent") ?? default, Children = [Icons.Icon(Icons.Check, 18)] }]
            : [Label(choice)],
    };

    private static Text Label(Choice choice) => new() { Content = choice.Label, FlexGrow = 1, FlexShrink = 1 };
}
