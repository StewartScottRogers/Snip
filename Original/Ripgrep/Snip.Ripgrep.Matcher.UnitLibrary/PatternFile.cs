namespace Snip.Ripgrep.Matcher;

/// <summary>Reads ripgrep's <c>-f</c>, <c>--file</c> patterns: one per line.</summary>
public static class PatternFile
{
    /// <summary>
    /// The patterns in <paramref name="content"/>: each line is one, without its line feed or a carriage
    /// return before it; a final line feed does not start another, so an empty file has none.
    /// </summary>
    /// <param name="content">The pattern file's text.</param>
    public static IReadOnlyList<string> ReadPatterns(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        List<string> patterns = [];
        int start = 0;
        while (start < content.Length)
        {
            int end = content.IndexOf('\n', start);
            int next = end < 0 ? content.Length : end + 1;
            int lineEnd = end < 0 ? content.Length : end;
            lineEnd -= lineEnd > start && content[lineEnd - 1] == '\r' ? 1 : 0;
            patterns.Add(content[start..lineEnd]);
            start = next;
        }

        return patterns;
    }
}
