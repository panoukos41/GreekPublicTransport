namespace GPT.UI.Android.Features.Settings;

/// <summary>
/// An open-source library the app ships, its licence (SPDX id) and its site.
/// </summary>
public sealed record Licence(string Name, string Id, string Url)
{
    /// <summary>
    /// The libraries of the Android app, its own and the ones they bring, and its icon.
    /// </summary>
    public static readonly Licence[] All =
    [
        new(".NET (Microsoft.Extensions, Microsoft.Data.Sqlite)", "MIT", "https://github.com/dotnet"),
        new("FastExpressionCompiler", "MIT", "https://github.com/dadhi/FastExpressionCompiler"),
        new("Fisher", "MIT", "https://fisher.jasperfx.net/"),
        new("Flurl", "MIT", "https://flurl.dev/"),
        new("Goo", "MIT", "https://github.com/obselate/goo"),
        new("Goo.Widgets", "MIT", "https://github.com/obselate/goo-widgets"),
        new("ImTools", "MIT", "https://github.com/dadhi/ImTools"),
        new("JasperFx", "MIT", "https://github.com/jasperfx/jasperfx"),
        new("NewBitLabs.Primitives", "MIT", "https://github.com/newbitlabs/sdk"),
        new("Polly", "BSD-3-Clause", "https://github.com/App-vNext/Polly"),
        new("R3", "MIT", "https://github.com/Cysharp/R3"),
        new("Spectre.Console", "MIT", "https://github.com/spectreconsole/spectre.console"),
        new("SQLite", "Public domain", "https://sqlite.org/"),
        new("SQLitePCLRaw", "Apache-2.0", "https://github.com/ericsink/SQLitePCL.raw"),
        new("Unicode.Bidi", "MIT", "https://github.com/erikbra/unicode-bidi-net"),
        new("Weasel", "MIT", "https://github.com/JasperFx/weasel"),
        new("with icons (the app icon)", "MIT", "https://github.com/withevergrow/withicons"),
    ];
}
