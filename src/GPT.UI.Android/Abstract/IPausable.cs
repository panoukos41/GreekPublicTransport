namespace GPT.UI.Android.Abstract;

/// <summary>
/// A page that stops its work while it is not shown (under another page, closed and kept for reuse, the app in the
/// background) and starts it again when it is. A page starts shown: it starts its work when it is mounted.
/// </summary>
public interface IPausable
{
    /// <summary>
    /// The page is shown again: starts its work.
    /// </summary>
    void Start();

    /// <summary>
    /// The page is no longer shown: stops its work.
    /// </summary>
    void Pause();
}
