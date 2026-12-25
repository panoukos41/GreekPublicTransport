namespace GPT.Primitives;

/// <summary>
/// Class that stores descriptions for certain languages.
/// </summary>
public sealed class Description
{
    public string? English { get; init; }

    public string? Greek { get; init; }

    /// <summary>
    /// The Greek text, or the English one when it has none.
    /// </summary>
    public override string ToString() => Either(Greek, English);

    // OASA sends "" for a missing text, not null.
    private static string Either(string? first, string? second) =>
        string.IsNullOrEmpty(first) ? second ?? string.Empty : first;

    public static implicit operator string(Description d) => d.ToString();
}
