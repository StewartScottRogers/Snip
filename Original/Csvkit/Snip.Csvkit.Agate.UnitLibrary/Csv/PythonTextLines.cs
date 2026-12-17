namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// Splits text into lines as iterating a Python text file opened with <c>newline=''</c> does: a line
/// ends after <c>\n</c>, <c>\r\n</c> or a lone <c>\r</c>, and keeps its ending.
/// </summary>
public static class PythonTextLines
{
    private static readonly char[] LineBreaks = ['\r', '\n'];

    /// <summary>Splits <paramref name="text"/> into lines, each keeping its line ending.</summary>
    /// <param name="text">The whole text.</param>
    /// <returns>The lines; the last has no ending when the text does not end with one.</returns>
    public static IReadOnlyList<string> SplitKeepingLineEnds(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<string> lines = [];
        int start = 0;
        while (start < text.Length)
        {
            int lineBreak = text.IndexOfAny(LineBreaks, start);
            int end = lineBreak < 0 ? text.Length : lineBreak + LineBreakLength(text, lineBreak);
            lines.Add(text[start..end]);
            start = end;
        }

        return lines;
    }

    private static int LineBreakLength(string text, int index) =>
        text.AsSpan(index).StartsWith("\r\n", StringComparison.Ordinal) ? 2 : 1;
}
