namespace Snip.Eza.Render.Colours.Theme;

/// <summary>The SGR text attributes an <see cref="AnsiStyle"/> can switch on.</summary>
[Flags]
public enum AnsiAttributes
{
    /// <summary>No attribute.</summary>
    None = 0,

    /// <summary>Bold, SGR code 1.</summary>
    Bold = 1,

    /// <summary>Dimmed, SGR code 2.</summary>
    Dimmed = 2,

    /// <summary>Italic, SGR code 3.</summary>
    Italic = 4,

    /// <summary>Underline, SGR code 4.</summary>
    Underline = 8,

    /// <summary>Blink, SGR code 5.</summary>
    Blink = 16,

    /// <summary>Reverse video, SGR code 7.</summary>
    Reverse = 32,

    /// <summary>Hidden, SGR code 8.</summary>
    Hidden = 64,

    /// <summary>Strikethrough, SGR code 9.</summary>
    Strikethrough = 128,
}
