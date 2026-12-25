using Goo;

namespace GPT.UI.Android.Common;

/// <summary>
/// The look of the app: our colours for light and dark as Goo theme tokens, the names Goo.Widgets reads
/// (<c>accent</c>, <c>canvas</c>, <c>panel</c>, <c>text</c>, ...). Views read these tokens, never colours of their own.
/// </summary>
public static class AppTheme
{
    public const double CardRadius = 16;
    public const double ControlRadius = 12;

    /// <summary>
    /// How long a pressed or selected colour takes to change.
    /// </summary>
    public static readonly TimeSpan Press = TimeSpan.FromMilliseconds(150);

    /// <summary>
    /// How long a page, a sheet or a section takes to come in.
    /// </summary>
    public static readonly TimeSpan Move = TimeSpan.FromMilliseconds(220);

    public static Theme Create()
    {
        var light = Tokens(
            accent: Color.Hex(0x2563EB),
            canvas: Color.Hex(0xF2F3F5),
            panel: Color.Hex(0xFFFFFF),
            border: Color.Hex(0xE3E5E8),
            text: Color.Hex(0x1A1C1E),
            mutedText: Color.Hex(0x5F6368),
            pressed: Color.Hex(0x000000, 0.08)
        );

        light.Dark = Tokens(
            accent: Color.Hex(0x5B8DEF),
            canvas: Color.Hex(0x121316),
            panel: Color.Hex(0x1E1F23),
            border: Color.Hex(0x2E3035),
            text: Color.Hex(0xECEDEF),
            mutedText: Color.Hex(0x9AA0A6),
            pressed: Color.Hex(0xFFFFFF, 0.12)
        );

        return light;
    }

    private static Theme Tokens(Color accent, Color canvas, Color panel, Color border, Color text, Color mutedText, Color pressed)
    {
        var theme = new Theme
        {
            BackgroundColor = canvas,
            Color = text,
        };

        theme
            .SetColor("accent", accent)
            .SetColor("accent-hover", accent)
            .SetColor("accent-pressed", accent.WithOpacity(0.85))
            .SetColor("on-accent", Color.Hex(0xFFFFFF))
            .SetColor("focus", accent)
            .SetColor("link", accent)
            .SetColor("canvas", canvas)
            .SetColor("sunken", canvas)
            .SetColor("panel", panel)
            .SetColor("raised", panel)
            .SetColor("field", panel)
            .SetColor("border", border)
            .SetColor("input-border", border)
            .SetColor("text", text)
            .SetColor("muted-text", mutedText)
            .SetColor("hover", pressed)
            .SetColor("pressed", pressed)
            .SetColor("active", accent.WithOpacity(0.14))
            .SetColor("badge", accent.WithOpacity(0.15))
            .SetMetric("control-radius", ControlRadius)
            .SetMetric("panel-radius", CardRadius);

        return theme;
    }
}
