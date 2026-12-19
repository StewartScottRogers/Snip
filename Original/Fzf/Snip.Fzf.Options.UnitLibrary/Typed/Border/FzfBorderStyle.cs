namespace Snip.Fzf.Options.Typed.Border;

/// <summary>A border style of fzf 0.76.0 (<c>tui.BorderShape</c>), as the border options name it.</summary>
public enum FzfBorderStyle
{
    /// <summary>No style given: the finder picks the section's own default.</summary>
    Undefined,

    /// <summary><c>line</c>: a single line between sections.</summary>
    Line,

    /// <summary><c>none</c>: no border.</summary>
    None,

    /// <summary><c>rounded</c>: a box with rounded corners.</summary>
    Rounded,

    /// <summary><c>sharp</c>: a box with square corners.</summary>
    Sharp,

    /// <summary><c>bold</c>: a box in heavy lines.</summary>
    Bold,

    /// <summary><c>block</c>: a box in full blocks.</summary>
    Block,

    /// <summary><c>thinblock</c>: a box in thin blocks.</summary>
    ThinBlock,

    /// <summary><c>double</c>: a box in double lines.</summary>
    Double,

    /// <summary><c>horizontal</c>: lines above and below.</summary>
    Horizontal,

    /// <summary><c>vertical</c>: lines left and right.</summary>
    Vertical,

    /// <summary><c>top</c>: a line above.</summary>
    Top,

    /// <summary><c>bottom</c>: a line below.</summary>
    Bottom,

    /// <summary><c>left</c>: a line on the left.</summary>
    Left,

    /// <summary><c>right</c>: a line on the right.</summary>
    Right,

    /// <summary><c>inline</c>: a separator inside the list's border (header and footer only).</summary>
    Inline,

    /// <summary><c>dashed</c>: a box in dashed lines.</summary>
    Dashed,
}
