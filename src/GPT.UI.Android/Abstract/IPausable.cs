namespace GPT.UI.Android.Abstract;

/// <summary>
/// A page that works only while it is shown, not under another page, closed and kept for reuse or with the app in the
/// background. It does not start by itself: the navigator starts and pauses it.
/// </summary>
public interface IPausable
{
    /// <summary>
    /// The page is shown, for the first time or again: starts its work.
    /// </summary>
    void Start();

    /// <summary>
    /// The page is no longer shown: stops its work.
    /// </summary>
    void Pause();
}
