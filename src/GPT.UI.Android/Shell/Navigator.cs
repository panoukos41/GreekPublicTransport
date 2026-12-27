using Goo;
using GPT.Features.Bus;
using GPT.Primitives;
using GPT.UI.Android.Abstract;
using GPT.UI.Features.Bus;
using GPT.UI.Android.Features.Bus;
using GPT.UI.Android.Features.Settings;

namespace GPT.UI.Android.Shell;

/// <summary>
/// The navigation stack of the shell: the root page (the lines), which is never closed, and the pages opened on top
/// of it, the root again too. The shell shows the top one; a page opens other pages through it. The pages closed with
/// back stay mounted (the last five) and opening one of them again brings it back as it was; opening the page shown
/// does nothing. A page that is <see cref="IPausable"/> pauses while it is not shown, and the page shown while the
/// app is in the background. Use it on the UI thread only.
/// </summary>
public sealed class Navigator
{
    private const int KeptPages = 5;

    private readonly IServiceProvider _services;
    private readonly State<List<ShellPage>> _stack;
    private readonly List<ShellPage> _kept = [];
    private bool _paused;

    public Navigator(IServiceProvider services, Overlay overlay)
    {
        _services = services;
        Overlay = overlay;
        _stack = new([new ShellPage(new Location.Oasa.Lines(), "OASA", _ => new LineCollectionPage(services, this))]);
    }

    /// <summary>
    /// Where a page shows its sheets and dialogs.
    /// </summary>
    public Overlay Overlay { get; }

    /// <summary>
    /// The pages from the root to the one shown; the root is in it once for every time it was opened.
    /// </summary>
    public IReadOnlyList<ShellPage> Stack => _stack.Value;

    /// <summary>
    /// The pages closed with back, the last one closed last; they stay mounted to be opened again.
    /// </summary>
    public IReadOnlyList<ShellPage> Kept => _kept;

    public ShellPage Shown => Stack[^1];

    public bool CanGoBack => Stack.Count > 1;

    /// <summary>
    /// Closes the page shown, false when it is the root and there is nothing to go back to.
    /// </summary>
    public bool Back()
    {
        var stack = _stack.Value;
        if (stack.Count < 2) return false;

        var closed = stack[^1];
        stack.RemoveAt(stack.Count - 1);
        if (closed != stack[0]) Keep(closed);
        Changed(closed);
        return true;
    }

    /// <summary>
    /// Opens the lines: the root page as it was, on top of the page shown.
    /// </summary>
    public void OpenLines() => Open(Stack[0]);

    public void OpenMasterLine(MasterLine master) => OpenMasterLine(master.Id, MasterLineViewModel.TitleOf(master));

    /// <summary>
    /// Opens the page of a master line, it shows <paramref name="title"/> until it is loaded; with
    /// <paramref name="lineId"/> and <paramref name="routeId"/> it shows that route, also on the page when it is
    /// already shown or kept.
    /// </summary>
    public void OpenMasterLine(string id, string title, string? lineId = null, string? routeId = null)
    {
        var opened = new ShellPage(new Location.Oasa.Lines(id), title, page => new MasterLinePage(_services, this, page, id, lineId, routeId));
        Open(opened);
        if (Shown != opened && lineId is not null && routeId is not null) (Shown.Content as MasterLinePage)?.ShowRoute(lineId, routeId);
    }

    /// <param name="hints">Suggested as the hint of its bookmark, eg: the line it was opened from; the first is filled in.</param>
    public void OpenStop(Stop stop, string[]? hints = null) => OpenStop(stop.Id, StopViewModel.TitleOf(stop), hints);

    /// <summary>
    /// Opens the page of a stop, it shows <paramref name="title"/> until it is loaded.
    /// </summary>
    /// <param name="hints">Suggested as the hint of its bookmark, eg: the line it was opened from; the first is filled in.</param>
    public void OpenStop(string id, string title, string[]? hints = null) =>
        Open(new ShellPage(new Location.Oasa.Stops(id), title, page => new StopPage(_services, this, page, id, hints ?? [])));

    /// <summary>
    /// Opens the settings.
    /// </summary>
    public void OpenSettings() => Open(new ShellPage(Location.Settings.Value, "Settings", _ => new SettingsPage(_services)));

    /// <summary>
    /// Opens the page at <paramref name="location"/>, it shows <paramref name="title"/> until it is loaded.
    /// </summary>
    public void Open(Location location, string title)
    {
        switch (location)
        {
            case Location.Oasa.Lines { Id: null }: OpenLines(); break;
            case Location.Oasa.Lines { Id: { } id }: OpenMasterLine(id, title); break;
            case Location.Oasa.Stops { Id: var id }: OpenStop(id, title); break;
            case Location.Settings: OpenSettings(); break;
        }
    }

    /// <summary>
    /// The pages over the root, each as its location and title, for <see cref="Restore"/>.
    /// </summary>
    public string[] Save() => [.. _stack.Value.Skip(1).Select(static page => $"{page.Location}\n{page.Title}")];

    /// <summary>
    /// Opens again the pages of <see cref="Save"/> (eg: after Android created the activity again), it skips what it
    /// does not know.
    /// </summary>
    public void Restore(IEnumerable<string> pages)
    {
        foreach (var saved in pages)
        {
            if (saved.Split('\n', 2) is [var path, var title] && Location.TryParse(path, out var location)) Open(location, title);
        }
    }

    /// <summary>
    /// The content of <paramref name="page"/> is mounted: it starts when it is the page shown.
    /// </summary>
    public void Mounted(ShellPage page)
    {
        if (page == Shown && !_paused) (page.Content as IPausable)?.Start();
    }

    /// <summary>
    /// The app went to the background: the page shown pauses.
    /// </summary>
    public void Pause()
    {
        if (_paused) return;

        _paused = true;
        (Shown.Content as IPausable)?.Pause();
    }

    /// <summary>
    /// The app came back: the page shown starts again.
    /// </summary>
    public void Start()
    {
        if (!_paused) return;

        _paused = false;
        (Shown.Content as IPausable)?.Start();
    }

    // A closed page opened again comes back as it was; the page shown is not opened twice.
    private void Open(ShellPage page)
    {
        var hidden = Shown;
        if (page.Location == hidden.Location) return;

        var kept = _kept.FindLastIndex(closed => closed.Location == page.Location);
        if (kept >= 0)
        {
            page = _kept[kept];
            _kept.RemoveAt(kept);
        }

        _stack.Value.Add(page);
        Changed(hidden);
    }

    // The oldest kept page past five is dropped: the shell unmounts it.
    private void Keep(ShellPage page)
    {
        _kept.Add(page);
        if (_kept.Count > KeptPages) _kept.RemoveAt(0);
    }

    // A new page is not created yet: it starts when it is mounted.
    private void Changed(ShellPage hidden)
    {
        _stack.Notify();
        (hidden.Content as IPausable)?.Pause();
        (Shown.Content as IPausable)?.Start();
    }
}
