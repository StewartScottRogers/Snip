namespace Snip.Ripgrep.Matcher;

/// <summary>The line terminator ripgrep's <c>^</c> and <c>$</c> anchors see.</summary>
public enum LineTerminator
{
    /// <summary>A line feed (ripgrep's default).</summary>
    LineFeed,

    /// <summary><c>--crlf</c>: a line feed, or a carriage return and line feed taken as one terminator.</summary>
    CarriageReturnLineFeed,

    /// <summary><c>--null-data</c>: a NUL byte.</summary>
    Nul,
}
