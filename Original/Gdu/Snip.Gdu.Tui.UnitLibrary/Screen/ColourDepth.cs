namespace Snip.Gdu.Tui.Screen;

/// <summary>The colours a terminal can show.</summary>
internal enum ColourDepth
{
    /// <summary>Any red, green and blue value.</summary>
    TrueColour,

    /// <summary>The 256-colour palette: a red, green and blue value becomes its nearest entry.</summary>
    Palette256,

    /// <summary>None: text on a light background is drawn reversed.</summary>
    None,
}
