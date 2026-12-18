namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>How an <see cref="FzfColor"/> is given.</summary>
public enum FzfColorKind
{
    /// <summary>No colour is set, so the element takes its colour from the one it inherits from.</summary>
    Undefined,

    /// <summary>The terminal's own default colour (<c>-1</c> in a <c>--color</c> specification).</summary>
    Default,

    /// <summary>One of the 256 ANSI colours, <c>0</c> to <c>255</c> (the named colours are <c>0</c> to <c>15</c>).</summary>
    Ansi,

    /// <summary>A 24-bit colour given as <c>#rrggbb</c>.</summary>
    Rgb,
}
