namespace Snip.Bat.Themes.Engine;

/// <summary>The font styles a TextMate theme's <c>fontStyle</c> setting names.</summary>
[Flags]
public enum FontStyles
{
    /// <summary>No style: <c>normal</c>, <c>regular</c> or an empty setting.</summary>
    None = 0,

    /// <summary><c>bold</c>.</summary>
    Bold = 1,

    /// <summary><c>underline</c>.</summary>
    Underline = 2,

    /// <summary><c>italic</c>.</summary>
    Italic = 4,
}
