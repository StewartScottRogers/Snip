namespace Snip.Bat.Decorations.Style;

/// <summary>
/// How bat lays out a line longer than the terminal width.
/// </summary>
public enum WrappingMode
{
    /// <summary>The line is written whole (<c>--wrap=never</c>, <c>-S</c>).</summary>
    Never,

    /// <summary>The line breaks at the last character that fits (<c>--wrap=character</c>, <c>auto</c>).</summary>
    Character,

    /// <summary>The line breaks at the last whitespace that fits, and a word too long for a line breaks by character (<c>--wrap=word</c>).</summary>
    Word,
}
