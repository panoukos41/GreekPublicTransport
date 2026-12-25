namespace GPT.Common.Storage;

/// <summary>
/// When a set of documents was saved in the bus storage, eg: the routes of a line.
/// </summary>
/// <param name="Id">The key of the set in its tenant, eg: <c>routes/1</c>.</param>
public sealed record CacheEntry(string Id, DateTimeOffset Saved);
