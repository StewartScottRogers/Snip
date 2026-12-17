using System.Text;

namespace Snip.Jq.Parser;

/// <summary>
/// Renders an error against the program's source as jq-1.8.2's <c>locfile_locate</c> does: the message with its line and
/// column, the program line indented four spaces, and a caret under the span.
/// </summary>
public static class JqErrorRenderer
{
    private const string Indent = "    ";

    /// <summary>
    /// Renders one error.
    /// </summary>
    /// <param name="source">The program's UTF-8 bytes.</param>
    /// <param name="error">The error.</param>
    /// <param name="newline">The line ending to write: CR LF for jq's Windows build, LF elsewhere.</param>
    /// <returns>The three lines jq writes to stderr for the error, each ending in <paramref name="newline"/>.</returns>
    public static string Render(ReadOnlySpan<byte> source, JqSyntaxError error, string newline)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(newline);
        int lineNumber = 1 + source[..error.Start].Count((byte)'\n');
        int lineStart = source[..error.Start].LastIndexOf((byte)'\n') + 1;
        int newlineAt = source[lineStart..].IndexOf((byte)'\n');
        int lineEnd = newlineAt < 0 ? source.Length : lineStart + newlineAt;
        int underlineEnd = Math.Min(error.End, Math.Max(lineEnd, error.Start + 1));
        int underlineLength = Math.Max(0, underlineEnd - error.Start);
        string underline = new string(' ', Math.Max(0, underlineEnd - lineStart - underlineLength)) + new string('^', underlineLength);
        return $"jq: error: {error.Message} at <top-level>, line {lineNumber}, column {error.Start - lineStart + 1}:{newline}"
            + $"{Indent}{Encoding.UTF8.GetString(source[lineStart..lineEnd])}{newline}"
            + $"{Indent}{underline}{newline}";
    }
}
