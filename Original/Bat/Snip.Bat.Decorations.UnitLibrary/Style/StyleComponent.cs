namespace Snip.Bat.Decorations.Style;

/// <summary>
/// One of bat's <c>--style</c> components, as a flag so a set of them is one value.
/// </summary>
[Flags]
public enum StyleComponent
{
    /// <summary>No component: bat's <c>plain</c> style.</summary>
    None = 0,

    /// <summary><c>changes</c>: the Git change marker column.</summary>
    Changes = 1,

    /// <summary><c>grid</c>: the horizontal lines and the vertical border after the panel.</summary>
    Grid = 2,

    /// <summary><c>rule</c>: a horizontal line between files.</summary>
    Rule = 4,

    /// <summary><c>header-filename</c>: the <c>File: name</c> header line.</summary>
    HeaderFilename = 8,

    /// <summary><c>header-filesize</c>: the <c>Size: n</c> header line.</summary>
    HeaderFilesize = 16,

    /// <summary><c>numbers</c>: the line number column.</summary>
    LineNumbers = 32,

    /// <summary><c>snip</c>: the <c>8&lt;</c> line between line ranges.</summary>
    Snip = 64,
}
