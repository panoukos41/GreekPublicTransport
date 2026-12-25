using GPT.Features.Bookmarks;

namespace GPT.UI.Android.Features.Bookmarks;

/// <summary>
/// The bookmark of a page and the hints it suggests, eg: the line a stop was opened from.
/// </summary>
public sealed record BookmarkOffer(Bookmark Bookmark, string[] Hints);
