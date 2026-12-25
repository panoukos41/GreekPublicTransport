using Goo;
using GPT.Primitives;
using GPT.UI.Android.Features.Bookmarks;

namespace GPT.UI.Android.Shell;

/// <summary>
/// A page of the navigation stack: where it is (eg: <c>oasa/lines/21</c>), its title, which the page can change
/// while it is shown (eg: once it is loaded), the bookmark it offers and how its content is created.
/// </summary>
public sealed class ShellPage
{
    private static long s_next;
    private readonly State<string> _title;
    private readonly State<BookmarkOffer?> _offer = new(null);

    public ShellPage(Location location, string title, Func<ShellPage, Cell> create)
    {
        Key = $"{location}#{Interlocked.Increment(ref s_next)}";
        Location = location;
        _title = new(title);
        Create = () => Content = create(this);
    }

    /// <summary>
    /// Tells this page apart from every other one, the same location can be on the stack twice.
    /// </summary>
    public string Key { get; }

    public Location Location { get; }

    public string Title
    {
        get => _title.Value;
        set => _title.Value = value;
    }

    /// <summary>
    /// The bookmark of this page, set by the page once it is loaded; none until then.
    /// </summary>
    public BookmarkOffer? Offer
    {
        get => _offer.Value;
        set => _offer.Value = value;
    }

    /// <summary>
    /// Creates the content once, when the page is first shown; it is unmounted when the page is dropped.
    /// </summary>
    public Func<Cell> Create { get; }

    /// <summary>
    /// The content, once it is created.
    /// </summary>
    public Cell? Content { get; private set; }
}
