using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Pins the search of a file as one text (<c>-U</c>) against rg 16.0.0, through <see cref="LineSearcher"/>.</summary>
[TestClass]
public sealed class WholeTextSearchTests
{
    private const string Lines = "one\nbeta\ntwo one\nbeta x\nend\n";

    [TestMethod]
    [DataRow("one\\nbeta", 0, 0, false, false, -1L, "1:one,beta,two one,beta x")]
    [DataRow("^one\\nbeta", 1, 0, false, false, -1L, "1:one,beta|3-two one")]
    [DataRow("x\\nend", 0, 1, false, false, -1L, "3-two one|4:beta x,end")]
    [DataRow("x\\nend", 0, 9, false, false, -1L, "1-one|2-beta|3-two one|4:beta x,end")]
    [DataRow("^one$|^end$", 1, 1, false, false, -1L, "1:one|2-beta|--|4-beta x|5:end")]
    [DataRow("^one$|^end$", 9, 0, false, false, -1L, "1:one|2-beta|3-two one|4-beta x|5:end")]
    [DataRow("x\\nend", 0, 0, true, false, -1L, "1-one|2-beta|3-two one|4:beta x,end")]
    [DataRow("^one\\nbeta", 0, 0, true, false, -1L, "1:one,beta|3-two one|4-beta x|5-end")]
    [DataRow("one\\nbeta", 0, 0, false, false, 1L, "1:one,beta")]
    [DataRow("^one$|^beta x$", 9, 0, false, false, 1L, "1:one|2-beta|3-two one|4:beta x|5-end")]
    [DataRow("one\\nbeta", 0, 0, false, true, -1L, "5:end")]
    [DataRow("^one\\nbeta", 0, 0, false, true, -1L, "3:two one|4:beta x|5:end")]
    [DataRow("^two one$", 0, 0, false, true, -1L, "1:one|2:beta|4:beta x|5:end")]
    [DataRow("one\\nbeta", 0, 1, false, true, -1L, "4-beta x|5:end")]
    [DataRow("\\z", 0, 1, false, false, -1L, "5-end")]
    [DataRow("nomatch\\n", 0, 0, false, false, -1L, "")]
    public void Search_AcrossLines_ReportsWhatRipgrepPrints(string pattern, int after, int before, bool passthru, bool invert, long maxCount, string expected)
    {
        SearcherOptions options = new() { AfterContext = after, BeforeContext = before, Passthru = passthru, MaxCount = maxCount < 0 ? null : maxCount };

        Assert.AreEqual(expected, Search(pattern, Encoding.UTF8.GetBytes(Lines), options, invert));
    }

    [TestMethod]
    public void Search_TextThatIsNotAscii_ReportsByteOffsets()
    {
        byte[] input = [0xFF, .. "\u00e9 \U0001F600\none\nbeta"u8];

        SearchEvent found = Searcher(new MatcherOptions { Patterns = ["one\\nb"], Multiline = true }, new SearcherOptions()).Search(new MemoryStream(input)).Single();

        Assert.AreEqual(9L, found.ByteOffset);
        Assert.AreEqual(2L, found.LineNumber);
        Assert.AreEqual("one\nbeta", Encoding.UTF8.GetString(found.Line.Span));
        CollectionAssert.AreEqual(input, found.WholeText.ToArray());
    }

    [TestMethod]
    [DataRow(BinaryDetection.None, "1:one,beta|4:one,beta")]
    [DataRow(BinaryDetection.Convert, "binary@10|1:one,beta|4:one,beta")]
    [DataRow(BinaryDetection.Quit, "binary@10")]
    public void Search_NulByte_IsReportedFirst(BinaryDetection detection, string expected) =>
        Assert.AreEqual(expected, Search("^one\\nbeta", "one\nbeta\nx\0y\none\nbeta\n"u8.ToArray(), new SearcherOptions { BinaryDetection = detection }, invert: false));

    [TestMethod]
    public void Search_NoNulByteOrOneFarIn_IsNotBinary()
    {
        byte[] late = [.. "one\nbeta\n"u8, .. Enumerable.Repeat((byte)'x', 70000), 0];
        SearcherOptions options = new() { BinaryDetection = BinaryDetection.Quit };

        Assert.AreEqual("1:one,beta", Search("one\\nbeta", late, options, invert: false));
        Assert.AreEqual("1:one,beta", Search("one\\nbeta", "one\nbeta\n"u8.ToArray(), options, invert: false));
    }

    [TestMethod]
    public void Search_NulTerminatedRecordsAcrossRecords_ReportsRecords()
    {
        MatcherOptions matcher = new() { Patterns = ["one\\x00two"], Multiline = true, LineTerminator = LineTerminator.Nul };

        SearchEvent found = Searcher(matcher, new SearcherOptions { LineTerminator = LineTerminator.Nul }).Search(new MemoryStream("a\0one\0two\nx\0b"u8.ToArray())).Single();

        Assert.AreEqual(2L, found.LineNumber);
        Assert.AreEqual("one\0two\nx\0", Encoding.UTF8.GetString(found.Line.Span));
    }

    [TestMethod]
    public void Search_LastLineWithoutALineFeedPastMaxCount_IsStillToldApart()
    {
        SearcherOptions options = new() { AfterContext = 9, MaxCount = 1 };

        Assert.AreEqual("1:one|2-x|3:one", Search("^one$", "one\nx\none"u8.ToArray(), options, invert: false));
    }

    [TestMethod]
    public void Search_MoreThanTheLimit_ThrowsBeforeItIsHeld()
    {
        SearcherOptions options = new() { WholeTextLimit = 4, BufferCapacity = 3 };

        WholeTextTooLargeException tooLarge = Assert.ThrowsExactly<WholeTextTooLargeException>(() => Search("a\\n", "abcde"u8.ToArray(), options, invert: false));

        Assert.AreEqual("it holds more than 4 bytes, the most that snip can search across lines; --max-bytes searches its start", tooLarge.Message);
        Assert.AreEqual("1:a,bc", Search("a\\nb", "a\nbc"u8.ToArray(), options, invert: false));
    }

    [TestMethod]
    public void Search_ManyMatchesInOneLongLine_IsReportedOnce()
    {
        byte[] line = Encoding.UTF8.GetBytes(new string('a', 100000) + "\n");

        SearchEvent found = Searcher(new MatcherOptions { Patterns = ["a|\\s"], Multiline = true }, new SearcherOptions()).Search(new MemoryStream(line)).Single();

        Assert.AreEqual(line.Length, found.Line.Length);
    }

    private static string Search(string pattern, byte[] input, SearcherOptions options, bool invert) =>
        Render(Searcher(new MatcherOptions { Patterns = [pattern], Multiline = true, InvertMatch = invert }, options).Search(new MemoryStream(input)));

    private static LineSearcher Searcher(MatcherOptions matcher, SearcherOptions options) => new(RipgrepMatcher.Build(matcher), options);

    private static string Render(IEnumerable<SearchEvent> events) => string.Join('|', events.Select(found => found.Kind switch
    {
        SearchEventKind.Match => $"{found.LineNumber}:{TextOf(found)}",
        SearchEventKind.Context => $"{found.LineNumber}-{TextOf(found)}",
        SearchEventKind.ContextBreak => "--",
        _ => $"binary@{found.ByteOffset}",
    }));

    private static string TextOf(SearchEvent found) => Encoding.UTF8.GetString(found.Line.Span).TrimEnd('\n').Replace('\n', ',');
}
