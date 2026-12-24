using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What the matcher sees of a line.</summary>
internal static class LineText
{
    /// <summary>The line's text without its terminator. Bytes that are not UTF-8 become U+FFFD.</summary>
    /// <param name="line">The line.</param>
    /// <param name="terminator">The byte that ends a line.</param>
    internal static string Of(ReadLine line, byte terminator)
    {
        int length = line.Bytes[^1] == terminator ? line.Bytes.Length - 1 : line.Bytes.Length;
        return Encoding.UTF8.GetString(line.Bytes, 0, length);
    }
}
