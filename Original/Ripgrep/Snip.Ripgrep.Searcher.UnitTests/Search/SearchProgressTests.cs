using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>The bytes searched, each number measured with rg 16.0.0 <c>--stats</c> on the same bytes: a walked file quits at a NUL byte, a named one converts it.</summary>
[TestClass]
public sealed class SearchProgressTests
{
    private const int WholeFile = 280316;

    // 20,000 lines, four of every seven of them "hello": 280,316 bytes.
    private static readonly string Dense = Lines(number => number % 7 < 4);

    // The same with a "hello" on one line in a thousand: 348,770 bytes.
    private static readonly string Sparse = Lines(number => number % 1000 == 5);

    private static readonly string LongLine = "hello a\nb\n" + new string('x', 150000) + " hello\n" + Sparse;

    [TestMethod]
    [DataRow(65535, 0, 0, 0)]
    [DataRow(65536, 0, 0, 65523)]
    [DataRow(65536, 0, 3, 65506)]
    [DataRow(65536, 2, 0, 65472)]
    [DataRow(65536, 1, 1, 65489)]
    [DataRow(100000, 0, 0, 65523)]
    [DataRow(100000, 0, 3, 65506)]
    public void CountSearchedBytes_WalkedFileWithANul_IsWhereTheBufferThatHoldsItBegins(int nulAt, int before, int after, int expected)
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit, BeforeContext = before, AfterContext = after };

        Assert.AreEqual(expected, Count(WithNul(Sparse, nulAt), options));
    }

    [TestMethod]
    [DataRow(150020, 0, 0, 10)]
    [DataRow(150020, 2, 0, 8)]
    [DataRow(250020, 0, 0, 196608)]
    [DataRow(250020, 0, 3, 196591)]
    [DataRow(250020, 2, 0, 196557)]
    public void CountSearchedBytes_LineLongerThanTheBuffer_GrowsTheBufferAsRipgrepDoes(int nulAt, int before, int after, int expected)
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit, BeforeContext = before, AfterContext = after };

        Assert.AreEqual(expected, Count(WithNul(LongLine, nulAt), options));
    }

    [TestMethod]
    [DataRow("hello", 1, 0, false, 8, 8)]
    [DataRow("hello", 1, 2, false, 24, 24)]
    [DataRow("hello", 2, 9000, false, 121009, 121009)]
    [DataRow("hello", 1, 0, true, 65529, WholeFile)]
    [DataRow("hello", 2, 1, true, 65529, WholeFile)]
    [DataRow("hello", 2, 2, true, 65529, WholeFile)]
    [DataRow("nomatch", 1, 1, true, 16, 16)]
    [DataRow("line", 1, 1, true, 65529, WholeFile)]
    [DataRow("nomatch", 1, 0, false, WholeFile, WholeFile)]
    public void CountSearchedBytes_MaxCount_IsWhereRipgrepsSearcherStops(string pattern, int maxCount, int after, bool inverts, int expected, int expectedMapped)
    {
        MatcherOptions matcher = new() { Patterns = [pattern], InvertMatch = inverts };
        SearcherOptions options = new() { MaxCount = maxCount, AfterContext = after };

        Assert.AreEqual(expected, Count(Dense, options, matcher));
        Assert.AreEqual(expectedMapped, Count(Dense, options with { DetectBinaryInFirstBufferOnly = true }, matcher));
    }

    [TestMethod]
    [DataRow(1, 0, false, false, 8)]
    [DataRow(1, 2, false, false, 24)]
    [DataRow(null, 0, true, false, 46)]
    [DataRow(1, 0, false, true, WholeFile)]
    public void CountSearchedBytes_LinesTestedOneByOne_IsTheEndOfTheLastLineTested(int? maxCount, int after, bool stopOnNonmatch, bool passthru, int expected)
    {
        MatcherOptions matcher = new() { Patterns = ["hello"], Pcre2 = maxCount is not null };
        SearcherOptions options = new() { MaxCount = maxCount, AfterContext = after, StopOnNonmatch = stopOnNonmatch, Passthru = passthru };

        Assert.AreEqual(expected, Count(Dense, options, matcher));
    }

    [TestMethod]
    [DataRow(100000, 0, false, 65591)]
    [DataRow(100000, 2, false, 65529)]
    [DataRow(100000, 0, true, 65591)]
    [DataRow(30, 0, false, 8)]
    [DataRow(30, 0, true, 82)]
    [DataRow(30, 0, true, 65529, "nomatch")]
    public void CountSearchedBytes_StoppedAfterANul_IsPastTheMatchRipgrepHadFound(int nulAt, int before, bool inverts, int expected, string pattern = "hello")
    {
        MatcherOptions matcher = new() { Patterns = [pattern], InvertMatch = inverts };
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Convert, BeforeContext = before };

        Assert.AreEqual(expected, Count(WithNul(Dense, nulAt), options, matcher));
    }

    [TestMethod]
    [DataRow("a\nb\nhello\n", 1, 4)]
    [DataRow("a\nhello\n", 1, 8)]
    [DataRow("a\nhello\nb\nhello\nx\n", 2, 10)]
    [DataRow("a\nhello\nb\nhello\nx\n", 3, 10)]
    public void CountSearchedBytes_ContextAfterTheLimitWithoutAMatch_GoesBackToItsEnd(string text, int after, int expected)
    {
        MatcherOptions matcher = new() { Patterns = ["hello"], InvertMatch = true };
        SearcherOptions options = new() { MaxCount = 1, AfterContext = after };

        Assert.AreEqual(expected, Count(text, options, matcher));
        Assert.AreEqual(expected, Count(text, options with { DetectBinaryInFirstBufferOnly = true }, matcher));
    }

    [TestMethod]
    public void CountSearchedBytes_NoMatchAheadInTheBuffer_IsTheBuffersEnd() =>
        Assert.AreEqual(10, Count(LongLine, new SearcherOptions { MaxCount = 1 }, new MatcherOptions { Patterns = ["hello"], InvertMatch = true }));

    [TestMethod]
    [DataRow("hello \\d+\\n", null, false, WholeFile)]
    [DataRow("hello \\d+\\n", 1, false, WholeFile)]
    [DataRow("hello \\d+\\n", 1, true, WholeFile)]
    public void CountSearchedBytes_AcrossLines_IsTheEndOfTheText(string pattern, int? maxCount, bool inverts, int expected)
    {
        MatcherOptions matcher = new() { Patterns = [pattern], Multiline = true, InvertMatch = inverts };

        Assert.AreEqual(expected, Count(Dense, new SearcherOptions { MaxCount = maxCount }, matcher));
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(null)]
    public void CountSearchedBytes_NothingSearched_IsZero(long? maxCount) =>
        Assert.AreEqual(0, Count(string.Empty, new SearcherOptions { MaxCount = maxCount }));

    [TestMethod]
    [DataRow("FFFE", 0)]
    [DataRow("FFFE41", 3)]
    [DataRow("FFFE68000A00", 2)]
    [DataRow("FFFE68000A0041", 5)]
    [DataRow("FEFF0068000A41", 5)]
    [DataRow("FFFE3DD80A00", 4)]
    [DataRow("FFFE3DD8", 3)]
    [DataRow("FFFE3DD841", 3)]
    [DataRow("FFFE3DD83DD800DE", 7)]
    [DataRow("EFBBBF", 0)]
    [DataRow("EFBBBF680A", 2)]
    public void CountSearchedBytes_ByteOrderMark_CountsTheDecodedBytes(string bytes, int expected) =>
        Assert.AreEqual(expected, Count(Convert.FromHexString(bytes), new SearcherOptions(), new MatcherOptions { Patterns = ["x"] }));

    [TestMethod]
    [DataRow(4095, 0, 0)]
    [DataRow(4096, 0, 4082)]
    [DataRow(4096, 2, 4066)]
    [DataRow(20000, 0, 16381)]
    [DataRow(100000, 0, 98304)]
    public void CountSearchedBytes_Utf16FileWithANul_IsReadInPiecesOf8KiB(int nulAt, int before, int expected)
    {
        byte[] bytes = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes(WithNul(Dense, nulAt))];
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit, BeforeContext = before };

        Assert.AreEqual(expected, Count(bytes, options, new MatcherOptions { Patterns = ["hello"] }));
    }

    [TestMethod]
    public void Search_NullProgress_Throws()
    {
        LineSearcher searcher = new(RipgrepMatcher.Build(new MatcherOptions { Patterns = ["x"] }), new SearcherOptions());

        Assert.ThrowsExactly<ArgumentNullException>(() => searcher.Search(Stream.Null, null!));
    }

    private static string Lines(Func<int, bool> isMatch) =>
        string.Concat(Enumerable.Range(0, 20000).Select(number => isMatch(number) ? $"hello {number}\n" : $"line {number} filler\n"));

    private static string WithNul(string text, int at) => text[..at] + "\0" + text[(at + 1)..];

    private static long Count(string text, SearcherOptions options) => Count(text, options, new MatcherOptions { Patterns = ["hello"] });

    private static long Count(string text, SearcherOptions options, MatcherOptions matcher) => Count(Encoding.Latin1.GetBytes(text), options, matcher);

    // As ripgrep's standard printer does, stops at the first line after a NUL byte.
    private static long Count(byte[] bytes, SearcherOptions options, MatcherOptions matcher)
    {
        SearchProgress progress = new();
        bool isBinary = false;
        foreach (SearchEvent found in new LineSearcher(RipgrepMatcher.Build(matcher), options).Search(new MemoryStream(bytes), progress))
        {
            if (isBinary && found.Kind != SearchEventKind.ContextBreak)
            {
                break;
            }

            isBinary |= found.Kind == SearchEventKind.BinaryData;
        }

        return progress.CountSearchedBytes();
    }
}
