namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>
/// The text attributes a <c>--color</c> specification sets on a theme element, with fzf 0.76.0's own bit
/// values (<c>tui.Attr</c>). The underline styles are a three-bit field that only counts with
/// <see cref="Underline"/>; as in fzf, giving two styles combines their bits.
/// </summary>
[Flags]
public enum FzfTextAttributes
{
    /// <summary>No attribute set, so the element inherits its attributes (fzf's <c>AttrUndefined</c>).</summary>
    None = 0,

    /// <summary><c>bold</c> or <c>strong</c>.</summary>
    Bold = 1,

    /// <summary><c>dim</c>.</summary>
    Dim = 1 << 1,

    /// <summary><c>italic</c>.</summary>
    Italic = 1 << 2,

    /// <summary><c>underline</c>, and each <c>underline-STYLE</c>.</summary>
    Underline = 1 << 3,

    /// <summary><c>blink</c>.</summary>
    Blink = 1 << 4,

    /// <summary><c>reverse</c>.</summary>
    Reverse = 1 << 6,

    /// <summary><c>strikethrough</c>.</summary>
    StrikeThrough = 1 << 7,

    /// <summary><c>regular</c>: clears the attributes given before it and stops the element inheriting any.</summary>
    Regular = 1 << 8,

    /// <summary><c>strip</c>: removes the input's own ANSI colours from the element.</summary>
    Strip = 1 << 12,

    /// <summary>The <c>underline-double</c> style bits.</summary>
    UnderlineDouble = 1 << 13,

    /// <summary>The <c>underline-curly</c> style bits.</summary>
    UnderlineCurly = 2 << 13,

    /// <summary>The <c>underline-dotted</c> style bits.</summary>
    UnderlineDotted = 3 << 13,

    /// <summary>The <c>underline-dashed</c> style bits.</summary>
    UnderlineDashed = 4 << 13,
}
