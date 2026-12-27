using Goo;

namespace GPT.UI.Android.Common;

/// <summary>
/// Mounts a cell and brings it in once: it slides from a few pixels away to its place and fades in.
/// </summary>
public sealed class Entrance : Cell
{
    private readonly Func<Cell> _create;
    private readonly bool _fill;
    private readonly Action? _mounted;
    private readonly Anim<Point> _offset;
    private readonly Anim<double> _opacity;

    /// <param name="from">Where it starts, from its place.</param>
    /// <param name="fill">Takes the whole space of its parent (a page), else only what its content needs (a sheet).</param>
    /// <param name="mounted">Called once, when it is mounted with its content.</param>
    public Entrance(Func<Cell> create, Point from, bool fill = true, Action? mounted = null)
    {
        _create = create;
        _fill = fill;
        _mounted = mounted;
        // Before the first build, so the content is never drawn in its place before it comes in.
        _offset = Animate(from);
        _opacity = Animate(0.0);
    }

    protected override void Mounted()
    {
        var motion = Motion.Tween(AppTheme.Move, Easing.EaseOut);
        _offset.To(new Point(0, 0), motion);
        _opacity.To(1.0, motion);
        _mounted?.Invoke();
    }

    protected override Blob Build() => new Column
    {
        FlexGrow = _fill ? 1 : 0,
        MinHeight = 0,
        Animated = new AnimatedStyle { Translate = _offset, Opacity = _opacity },
        Children = [Mount(_create, "content")],
    };
}
