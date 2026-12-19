namespace Snip.Fzf.Terminal.Model;

/// <summary>The text attributes of a cell, as fzf's <c>--color</c> names them.</summary>
[Flags]
public enum CellAttributes
{
    /// <summary>Plain text.</summary>
    None = 0,

    /// <summary><c>bold</c> (SGR 1).</summary>
    Bold = 1,

    /// <summary><c>dim</c> (SGR 2).</summary>
    Dim = 2,

    /// <summary><c>italic</c> (SGR 3).</summary>
    Italic = 4,

    /// <summary><c>underline</c> (SGR 4).</summary>
    Underline = 8,

    /// <summary><c>blink</c> (SGR 5).</summary>
    Blink = 16,

    /// <summary><c>reverse</c> (SGR 7).</summary>
    Reverse = 32,

    /// <summary><c>strikethrough</c> (SGR 9).</summary>
    Strikethrough = 64,
}
