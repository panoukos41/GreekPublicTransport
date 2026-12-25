using Goo;
using GPT.Features.Bus;
using GPT.UI.Android.Common;

namespace GPT.UI.Android.Features.Bus;

/// <summary>
/// A master line in a list: the number as a badge, the description and a chevron.
/// </summary>
public static class MasterLineRow
{
    public static Blob Of(Theme? theme, MasterLine master) => new Row
    {
        Gap = 12,
        AlignItems = AlignItems.Center,
        Children =
        [
            LineBadge.Of(theme, master.Name),
            new Text { Content = master.Description.ToString(), FlexGrow = 1, FlexShrink = 1 },
            new Container { Opacity = 0.5, Children = [Icons.Icon(Icons.Chevron, 16)] },
        ],
    };
}
