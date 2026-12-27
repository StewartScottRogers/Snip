using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>What the matcher sees of a line.</summary>
internal static class LineText
{
    /// <summary>The line's text without what ends it.</summary>
    /// <param name="line">The line.</param>
    /// <param name="matcher">What looks at the text.</param>
    /// <param name="terminator">What ends a line. Under <c>--crlf</c> that is mostly a carriage return and line feed together.</param>
    /// <param name="testsOneByOne">
    /// Whether ripgrep tests this line by itself. Under <c>--crlf</c> it then leaves a line feed without a carriage return in the text.
    /// </param>
    /// <param name="startsSearch">
    /// Whether ripgrep's search through the buffer starts at this line: the buffer begins with it, or the line before it had a match.
    /// </param>
    internal static SearchedText Of(ReadLine line, RipgrepMatcher matcher, LineTerminator terminator, bool testsOneByOne, bool startsSearch = true)
    {
        ReadOnlySpan<byte> bytes = line.Bytes;
        if (matcher.SeesAroundRecords && !testsOneByOne)
        {
            // With -U and --null-data ^ and $ take only a line feed for the end of a line, and see the NULs around a record.
            return SearchedText.Decode(startsSearch ? bytes : [0, .. bytes]);
        }

        int endingLength = terminator == LineTerminator.CarriageReturnLineFeed
            ? CrlfEndingLength(bytes, matcher, testsOneByOne)
            : (bytes[^1] == LastByteOf(terminator) ? 1 : 0);
        return SearchedText.Decode(bytes[..^endingLength]);
    }

    private static int CrlfEndingLength(ReadOnlySpan<byte> bytes, RipgrepMatcher matcher, bool testsOneByOne)
    {
        if (bytes.EndsWith("\r\n"u8))
        {
            return testsOneByOne || !matcher.MayMatchCarriageReturn ? 2 : 1;
        }

        return !testsOneByOne && bytes[^1] == (byte)'\n' ? 1 : 0;
    }

    /// <summary>The byte that ends a line.</summary>
    /// <param name="terminator">What ends a line.</param>
    internal static byte LastByteOf(LineTerminator terminator) => terminator == LineTerminator.Nul ? (byte)0 : (byte)'\n';
}
