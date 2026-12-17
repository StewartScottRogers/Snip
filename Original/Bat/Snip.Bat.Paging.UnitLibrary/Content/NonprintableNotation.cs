namespace Snip.Bat.Paging.Content;

/// <summary>
/// How <c>--show-all</c> draws a control byte (bat's <c>--nonprintable-notation</c>).
/// </summary>
public enum NonprintableNotation
{
    /// <summary>The Unicode Control Pictures block: U+2400 plus the byte, U+2421 for DEL (bat's default).</summary>
    Unicode,

    /// <summary>Caret notation: <c>^</c> then the byte plus 0x40, <c>^?</c> for DEL.</summary>
    Caret,
}
