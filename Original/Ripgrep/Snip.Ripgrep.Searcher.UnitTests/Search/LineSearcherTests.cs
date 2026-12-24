using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

[TestClass]
public sealed class LineSearcherTests
{
    // Lines l1..l12 with l4, l5 and l9 renamed m4, m5 and m9: the fixture every context case below was measured on with rg 16.0.0.
    private static readonly byte[] Numbered = Encoding.UTF8.GetBytes(
        string.Concat(Enumerable.Range(1, 12).Select(number => (number is 4 or 5 or 9 ? "m" : "l") + number + "\n")));

    [TestMethod]
    [DataRow("m", 0, 0, false, -1L, false, "4:m4|5:m5|9:m9")]
    [DataRow("m", 1, 0, false, -1L, false, "4:m4|5:m5|6-l6|--|9:m9|10-l10")]
    [DataRow("m", 0, 2, false, -1L, false, "2-l2|3-l3|4:m4|5:m5|--|7-l7|8-l8|9:m9")]
    [DataRow("m", 1, 1, false, -1L, false, "3-l3|4:m4|5:m5|6-l6|--|8-l8|9:m9|10-l10")]
    [DataRow("m", 2, 3, false, -1L, false, "1-l1|2-l2|3-l3|4:m4|5:m5|6-l6|7-l7|8-l8|9:m9|10-l10|11-l11")]
    [DataRow("m4|l7", 2, 0, false, -1L, false, "4:m4|5-m5|6-l6|7:l7|8-l8|9-m9")]
    [DataRow("m4|l8", 2, 0, false, -1L, false, "4:m4|5-m5|6-l6|--|8:l8|9-m9|10-l10")]
    [DataRow("m", 0, 0, true, -1L, false, "1-l1|2-l2|3-l3|4:m4|5:m5|6-l6|7-l7|8-l8|9:m9|10-l10|11-l11|12-l12")]
    [DataRow("m", 0, 0, true, 1L, false, "1-l1|2-l2|3-l3|4:m4|5-m5|6-l6|7-l7|8-l8|9-m9|10-l10|11-l11|12-l12")]
    [DataRow("m", 1, 0, false, 1L, false, "4:m4|5:m5")]
    [DataRow("m", 2, 0, false, 1L, false, "4:m4|5:m5|6-l6")]
    [DataRow("m", 3, 0, false, 2L, false, "4:m4|5:m5|6-l6|7-l7|8-l8")]
    [DataRow("m", 0, 0, false, 2L, false, "4:m4|5:m5")]
    [DataRow("m", 0, 0, false, 0L, false, "")]
    [DataRow("m", 0, 0, false, -1L, true, "4:m4|5:m5")]
    [DataRow("l", 1, 0, false, -1L, true, "1:l1|2:l2|3:l3|4-m4")]
    [DataRow("l", 3, 0, false, -1L, true, "1:l1|2:l2|3:l3|4-m4")]
    [DataRow("m", 1, 1, false, -1L, true, "3-l3|4:m4|5:m5|6-l6")]
    public void Search_ContextOptions_ReportsWhatRipgrepPrints(string pattern, int after, int before, bool passthru, long maxCount, bool stopOnNonmatch, string expected)
    {
        SearcherOptions options = new()
        {
            AfterContext = after,
            BeforeContext = before,
            Passthru = passthru,
            MaxCount = maxCount < 0 ? null : maxCount,
            StopOnNonmatch = stopOnNonmatch,
        };

        string found = Render(Searcher(pattern, options).Search(new MemoryStream(Numbered)));

        Assert.AreEqual(expected, found);
    }

    [TestMethod]
    public void Search_InvertMatchAfterMaxCount_ReportsSelectedAfterContextAsMatches()
    {
        LineSearcher searcher = Searcher(new MatcherOptions { Patterns = ["m"], InvertMatch = true }, new SearcherOptions { AfterContext = 1, MaxCount = 2 });

        string found = Render(searcher.Search(new MemoryStream(Numbered)));

        Assert.AreEqual("1:l1|2:l2|3:l3", found);
    }

    [TestMethod]
    [DataRow(false, false, "4:m4|5-m5|6-l6")]
    [DataRow(false, true, "4:m4|5-m5")]
    [DataRow(true, false, "1:l1|2-l2|3-l3")]
    public void Search_LinesTestedOneByOneAfterMaxCount_AreContext(bool inverts, bool stopOnNonmatch, string expected)
    {
        MatcherOptions matcher = new() { Patterns = ["m"], InvertMatch = inverts, Pcre2 = true };
        SearcherOptions options = new() { AfterContext = 2, MaxCount = 1, StopOnNonmatch = stopOnNonmatch };

        Assert.AreEqual(expected, Render(Searcher(matcher, options).Search(new MemoryStream(Numbered))));
    }

    [TestMethod]
    [DataRow(12L, "4:m4")]
    [DataRow(14L, "4:m4|5:m5")]
    [DataRow(0L, "")]
    public void Search_MaxBytes_SearchesOnlyThatManyBytes(long maxBytes, string expected)
    {
        string found = Render(Searcher("m", new SearcherOptions { MaxBytes = maxBytes }).Search(new MemoryStream(Numbered)));

        Assert.AreEqual(expected, found);
    }

    [TestMethod]
    [DataRow(BinaryDetection.Quit, "abc\0hello\n", "binary@3")]
    [DataRow(BinaryDetection.Quit, "hello\nabc\0x\nhello\n", "binary@9")]
    [DataRow(BinaryDetection.Convert, "abc\0hello\n", "binary@3|2:hello")]
    [DataRow(BinaryDetection.Convert, "hello\nabc\0x\nhello\n", "binary@9|1:hello|4:hello")]
    [DataRow(BinaryDetection.None, "hello\nabc\0x\nhello\n", "1:hello|3:hello")]
    [DataRow(BinaryDetection.Quit, "x\0y\nnothing\n", "binary@1")]
    public void Search_NulByte_ReportsItsOffsetAsRipgrepDoes(BinaryDetection detection, string text, string expected)
    {
        string found = Render(Searcher("hello", new SearcherOptions { BinaryDetection = detection }).Search(new MemoryStream(Encoding.UTF8.GetBytes(text))));

        Assert.AreEqual(expected, found);
    }

    [TestMethod]
    public void Search_QuitOnNulAfterFirstBuffer_ReportsEarlierMatchThenStops()
    {
        string found = Render(Searcher("hello", new SearcherOptions { BinaryDetection = BinaryDetection.Quit }).Search(new MemoryStream(BigBinary())));

        Assert.AreEqual("1:hello|binary@70012", found);
    }

    [TestMethod]
    public void Search_ConvertNulAfterFirstBuffer_KeepsSearchingPastIt()
    {
        List<SearchEvent> found = [.. Searcher("hello", new SearcherOptions { BinaryDetection = BinaryDetection.Convert }).Search(new MemoryStream(BigBinary()))];

        Assert.AreEqual("1:hello|binary@70012", Render(found.Take(2)));
        Assert.AreEqual(3, found.Count(found => found.Kind == SearchEventKind.Match));
    }

    [TestMethod]
    [DataRow("hi\n\0\nhi\n", false, "1:hi|binary@3")]
    [DataRow("h\nx\0\nhi\n", false, "1:h|binary@3")]
    [DataRow("hit\n\0\nhi\n", false, "binary@4")]
    [DataRow("hi\n\0\nhi\n", true, "binary@3")]
    public void Search_LineEndsInTheThreeBytesSniffedForAMark_IsSearchedBeforeMoreIsRead(string text, bool isMapped, string expected)
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit, DetectBinaryInFirstBufferOnly = isMapped };

        string found = Render(Searcher("h", options).Search(new MemoryStream(Encoding.ASCII.GetBytes(text))));

        Assert.AreEqual(expected, found);
    }

    [TestMethod]
    public void Search_EncodingNoneAndALineEndsInTheFirstThreeBytes_IsSearchedBeforeMoreIsRead()
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit, Encoding = SearchEncoding.None };

        Assert.AreEqual("1:hi|binary@3", Render(Searcher("h", options).Search(new MemoryStream("hi\n\0\nhi\n"u8.ToArray()))));
    }

    [TestMethod]
    public void Search_DetectBinaryInFirstBufferOnly_MissesLaterNulAsMemoryMappedRipgrepDoes()
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Convert, DetectBinaryInFirstBufferOnly = true };

        string found = Render(Searcher("hello", options).Search(new MemoryStream(BigBinary())));

        Assert.AreEqual("1:hello|14002:hello|14004:hello", found);
    }

    [TestMethod]
    public void Search_DetectBinaryInFirstBufferOnly_FindsNulInFirstBufferWithoutConvertingIt()
    {
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Convert, DetectBinaryInFirstBufferOnly = true };

        string found = Render(Searcher("hello", options).Search(new MemoryStream("abc\0hello\n"u8.ToArray())));

        Assert.AreEqual("binary@3|1:abc\\0hello", found.Replace("\0", "\\0", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Search_LineLongerThanBuffer_GrowsTheBuffer()
    {
        string found = Render(Searcher("gh", new SearcherOptions { BufferCapacity = 4 }).Search(new MemoryStream("abcdefgh\nij\n"u8.ToArray())));

        Assert.AreEqual("1:abcdefgh", found);
    }

    [TestMethod]
    public void Search_LastLineWithoutTerminator_IsSearched()
    {
        List<SearchEvent> found = [.. Searcher("lo$", new SearcherOptions()).Search(new MemoryStream("x\nhello"u8.ToArray()))];

        Assert.AreEqual("2:hello", Render(found));
        Assert.AreEqual(2L, found[0].ByteOffset);
    }

    [TestMethod]
    public void Search_NulTerminator_SplitsLinesOnNul()
    {
        LineSearcher searcher = Searcher(new MatcherOptions { Patterns = ["^b$"], LineTerminator = LineTerminator.Nul }, new SearcherOptions { LineTerminator = LineTerminator.Nul });

        string found = Render(searcher.Search(new MemoryStream("a\0b\0"u8.ToArray())));

        Assert.AreEqual("2:b", found);
    }

    [TestMethod]
    [DataRow(new byte[] { 0xFF, 0xFE, (byte)'h', 0, (byte)'i', 0, (byte)'\n', 0, (byte)'h', 0, (byte)'e', 0, (byte)'l', 0, (byte)'l', 0, (byte)'o', 0, (byte)'\n', 0 }, "auto")]
    [DataRow(new byte[] { 0xFE, 0xFF, 0, (byte)'h', 0, (byte)'i', 0, (byte)'\n', 0, (byte)'h', 0, (byte)'e', 0, (byte)'l', 0, (byte)'l', 0, (byte)'o', 0, (byte)'\n' }, "auto")]
    [DataRow(new byte[] { 0xFE, 0xFF, 0, (byte)'h', 0, (byte)'i', 0, (byte)'\n', 0, (byte)'h', 0, (byte)'e', 0, (byte)'l', 0, (byte)'l', 0, (byte)'o', 0, (byte)'\n' }, "utf-16le")]
    [DataRow(new byte[] { (byte)'h', 0, (byte)'i', 0, (byte)'\n', 0, (byte)'h', 0, (byte)'e', 0, (byte)'l', 0, (byte)'l', 0, (byte)'o', 0, (byte)'\n', 0 }, "utf-16le")]
    public void Search_Utf16_SearchesTranscodedTextWithOffsetsPastTheMark(byte[] bytes, string encoding)
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel(encoding), BinaryDetection = BinaryDetection.Convert };

        List<SearchEvent> found = [.. Searcher("hello", options).Search(new MemoryStream(bytes))];

        Assert.AreEqual("2:hello", Render(found));
        Assert.AreEqual(3L, found[0].ByteOffset);
    }

    [TestMethod]
    public void Search_EncodingNone_SearchesUtf16BytesAsTheyAre()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.None, BinaryDetection = BinaryDetection.Convert };
        byte[] bytes = [0xFF, 0xFE, (byte)'h', 0, (byte)'i', 0, (byte)'\n', 0];

        string found = Render(Searcher("hi", options).Search(new MemoryStream(bytes)));

        Assert.AreEqual("binary@3", found);
    }

    [TestMethod]
    [DataRow("auto", "^hello")]
    [DataRow("latin1", "h.llo")]
    public void Search_Utf8ByteOrderMark_IsStrippedWhateverTheEncoding(string encoding, string pattern)
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel(encoding) };

        List<SearchEvent> found = [.. Searcher(pattern, options).Search(new MemoryStream([0xEF, 0xBB, 0xBF, .. "hello\n"u8]))];

        Assert.AreEqual("1:hello", Render(found));
        Assert.AreEqual(0L, found[0].ByteOffset);
    }

    [TestMethod]
    public void Search_Utf8ByteOrderMarkWithAnotherEncoding_IsReadInTheEncodingNamed()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel("utf-16le") };

        List<SearchEvent> found = [.. Searcher("hi", options).Search(new MemoryStream([0xEF, 0xBB, 0xBF, (byte)'h', 0, (byte)'i', 0]))];

        CollectionAssert.AreEqual("hi"u8.ToArray(), found.Single().Line.ToArray());
    }

    [TestMethod]
    public void Search_BeforeRead_IsCalledBeforeEachReadOfTheInput()
    {
        int reads = 0;

        _ = Render(Searcher("x", new SearcherOptions { BeforeRead = () => reads++ }).Search(new MemoryStream("x\nyz\n"u8.ToArray())));

        Assert.AreEqual(3, reads);
    }

    [TestMethod]
    public void Search_Latin1_TranscodesToUtf8()
    {
        SearcherOptions options = new() { Encoding = SearchEncoding.FromLabel("latin1") };

        List<SearchEvent> found = [.. Searcher("café", options).Search(new MemoryStream([(byte)'c', (byte)'a', (byte)'f', 0xE9, (byte)'\n']))];

        CollectionAssert.AreEqual("café\n"u8.ToArray(), found.Single().Line.ToArray());
    }

    [TestMethod]
    public void Search_InputShorterThanByteOrderMark_IsSearched()
    {
        string found = Render(Searcher("x", new SearcherOptions()).Search(new MemoryStream("x"u8.ToArray())));

        Assert.AreEqual("1:x", found);
    }

    [TestMethod]
    public void Search_NullArgument_Throws()
    {
        RipgrepMatcher matcher = RipgrepMatcher.Build(new MatcherOptions { Patterns = ["x"] });
        using MemoryStream input = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => new LineSearcher(matcher, new SearcherOptions()).Search(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new LineSearcher(null!, new SearcherOptions()).Search(input));
        Assert.ThrowsExactly<ArgumentNullException>(() => new LineSearcher(matcher, null!).Search(input));
    }

    private static LineSearcher Searcher(string pattern, SearcherOptions options) =>
        Searcher(new MatcherOptions { Patterns = [pattern] }, options);

    private static LineSearcher Searcher(MatcherOptions matcher, SearcherOptions options) =>
        new(RipgrepMatcher.Build(matcher), options);

    // "hello", 14000 lines of "xxxx", "hello", a NUL line and "hello": the NUL sits at offset 70012, past the first 64 KiB read.
    private static byte[] BigBinary() =>
        Encoding.UTF8.GetBytes("hello\n" + string.Concat(Enumerable.Repeat("xxxx\n", 14000)) + "hello\n\0\nhello\n");

    private static string Render(IEnumerable<SearchEvent> events) => string.Join('|', events.Select(found => found.Kind switch
    {
        SearchEventKind.Match => $"{found.LineNumber}:{TextOf(found)}",
        SearchEventKind.Context => $"{found.LineNumber}-{TextOf(found)}",
        SearchEventKind.ContextBreak => "--",
        _ => $"binary@{found.ByteOffset}",
    }));

    private static string TextOf(SearchEvent found) => Encoding.UTF8.GetString(found.Line.Span).TrimEnd('\n', '\0');
}
