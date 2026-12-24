using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What the matcher sees of a line.</summary>
internal static class LineText
{
    /// <summary>The line's text without its terminator.</summary>
    /// <param name="line">The line.</param>
    /// <param name="terminator">The byte that ends a line.</param>
    internal static SearchedText Of(ReadLine line, byte terminator)
    {
        int length = line.Bytes[^1] == terminator ? line.Bytes.Length - 1 : line.Bytes.Length;
        return SearchedText.Decode(line.Bytes.AsSpan(0, length));
    }
}
