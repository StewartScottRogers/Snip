namespace Snip.Jq.Lexer;

/// <summary>
/// A line and column in a jq program, counted as jq counts them: lines from 1 at each line feed, columns from 1
/// in bytes of UTF-8.
/// </summary>
/// <param name="Line">The line, from 1.</param>
/// <param name="Column">The column in bytes, from 1.</param>
public sealed record JqSourceLocation(int Line, int Column)
{
    /// <summary>
    /// Finds the line and column of a byte offset in a program's UTF-8 bytes.
    /// </summary>
    /// <param name="source">The program's UTF-8 bytes.</param>
    /// <param name="offset">The byte offset, from 0 to the length of <paramref name="source"/>.</param>
    /// <returns>The offset's line and column.</returns>
    public static JqSourceLocation Locate(ReadOnlySpan<byte> source, int offset)
    {
        ReadOnlySpan<byte> before = source[..offset];
        int line = 1 + before.Count((byte)'\n');
        int column = offset - before.LastIndexOf((byte)'\n');
        return new JqSourceLocation(line, column);
    }
}
