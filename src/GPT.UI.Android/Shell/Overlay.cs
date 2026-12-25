using Goo;

namespace GPT.UI.Android.Shell;

/// <summary>
/// The overlay layer of the shell (a portal, in web terms): <see cref="Show"/> puts a view on top of everything over
/// a dimmed scrim. A tap outside it or the back of the phone closes the top one, <see cref="OverlayEntry.Close"/>
/// closes one from its own code; a closed view is unmounted. The view sits at the bottom (a sheet) unless it grows to
/// the whole height (a dialog). Use it on the UI thread only.
/// </summary>
public sealed class Overlay
{
    private readonly State<List<OverlayEntry>> _entries = new([]);

    /// <summary>
    /// The views shown, the last one on top.
    /// </summary>
    public IReadOnlyList<OverlayEntry> Entries => _entries.Value;

    public OverlayEntry Show(Func<OverlayEntry, Cell> create)
    {
        var entry = new OverlayEntry(this, create);
        _entries.Value.Add(entry);
        _entries.Notify();
        return entry;
    }

    /// <summary>
    /// Closes the view on top, false when nothing is shown.
    /// </summary>
    public bool CloseTop()
    {
        var entries = _entries.Value;
        if (entries.Count == 0) return false;

        entries.RemoveAt(entries.Count - 1);
        _entries.Notify();
        return true;
    }

    internal void Close(OverlayEntry entry)
    {
        if (_entries.Value.Remove(entry)) _entries.Notify();
    }
}

/// <summary>
/// A view shown in the <see cref="Overlay"/>.
/// </summary>
public sealed class OverlayEntry
{
    private static long s_next;
    private readonly Overlay _overlay;

    internal OverlayEntry(Overlay overlay, Func<OverlayEntry, Cell> create)
    {
        _overlay = overlay;
        Key = $"overlay#{Interlocked.Increment(ref s_next)}";
        Create = () => create(this);
    }

    public string Key { get; }

    /// <summary>
    /// Creates the view once, when it is first shown.
    /// </summary>
    public Func<Cell> Create { get; }

    public void Close() => _overlay.Close(this);
}
