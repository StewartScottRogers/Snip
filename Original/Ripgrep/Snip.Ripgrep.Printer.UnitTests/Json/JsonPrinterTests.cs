using System.Text;
using Snip.Ripgrep.Printer.Json;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Printer.UnitTests.Standard;

namespace Snip.Ripgrep.Printer.UnitTests.Json;

/// <summary>
/// Pins <see cref="JsonPrinter"/> against <c>rg --json</c> output measured from rg 16.0.0, with
/// each elapsed time set to the one rg reported for that run.
/// </summary>
[TestClass]
public sealed class JsonPrinterTests
{
    private const string AlphaWithContextEnd =
        "{\"type\":\"end\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"binary_offset\":null,\"stats\":{\"elapsed\":{\"secs\":0,\"nanos\":55500,\"human\":\"0.000056s\"},\"searches\":1,\"searches_with_match\":1,\"bytes_searched\":51,\"bytes_printed\":740,\"matched_lines\":2,\"matches\":3}}}\n";

    [TestMethod]
    public void Print_FileWithMatchesAndContext_WritesBeginMatchContextEndAndSummaryAsRgDoes()
    {
        // rg --json -C1 alpha a.txt
        string output = Print(new SteppingTimeProvider(TimeSpan.FromTicks(15655)), AlphaWithContext());

        Assert.AreEqual(
            "{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"a.txt\"}}}\n"
            + "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"alpha beta alpha\\n\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"alpha\"},\"start\":0,\"end\":5},{\"match\":{\"text\":\"alpha\"},\"start\":11,\"end\":16}]}}\n"
            + "{\"type\":\"context\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"bravo\\n\"},\"line_number\":2,\"absolute_offset\":17,\"submatches\":[]}}\n"
            + "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"delta alpha\\n\"},\"line_number\":3,\"absolute_offset\":23,\"submatches\":[{\"match\":{\"text\":\"alpha\"},\"start\":6,\"end\":11}]}}\n"
            + "{\"type\":\"context\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"tab\\there \\\"q\\\" \\\\u\\n\"},\"line_number\":4,\"absolute_offset\":35,\"submatches\":[]}}\n"
            + AlphaWithContextEnd
            + "{\"data\":{\"elapsed_total\":{\"human\":\"0.001566s\",\"nanos\":1565500,\"secs\":0},\"stats\":{\"bytes_printed\":740,\"bytes_searched\":51,\"elapsed\":{\"human\":\"0.000056s\",\"nanos\":55500,\"secs\":0},\"matched_lines\":2,\"matches\":3,\"searches\":1,\"searches_with_match\":1}},\"type\":\"summary\"}\n",
            output);
    }

    [TestMethod]
    public void Print_LineThatIsNotUtf8_WritesTheLineInBase64BytesForm()
    {
        // rg --json alpha b.txt, where b.txt holds "alpha", the byte 0xFF and a line feed.
        FileSearchResult file = PrinterFixture.File(
            "b.txt",
            7,
            TimeSpan.FromTicks(340),
            new SearchedLine(1, 0, [0x61, 0x6c, 0x70, 0x68, 0x61, 0xff, 0x0a], [new MatchSpan(0, 5)]));

        string output = Print(new SteppingTimeProvider(TimeSpan.FromTicks(16276)), file);

        Assert.AreEqual(
            "{\"type\":\"begin\",\"data\":{\"path\":{\"text\":\"b.txt\"}}}\n"
            + "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"b.txt\"},\"lines\":{\"bytes\":\"YWxwaGH/Cg==\"},\"line_number\":1,\"absolute_offset\":0,\"submatches\":[{\"match\":{\"text\":\"alpha\"},\"start\":0,\"end\":5}]}}\n"
            + "{\"type\":\"end\",\"data\":{\"path\":{\"text\":\"b.txt\"},\"binary_offset\":null,\"stats\":{\"elapsed\":{\"secs\":0,\"nanos\":34000,\"human\":\"0.000034s\"},\"searches\":1,\"searches_with_match\":1,\"bytes_searched\":7,\"bytes_printed\":229,\"matched_lines\":1,\"matches\":1}}}\n"
            + "{\"data\":{\"elapsed_total\":{\"human\":\"0.001628s\",\"nanos\":1627600,\"secs\":0},\"stats\":{\"bytes_printed\":229,\"bytes_searched\":7,\"elapsed\":{\"human\":\"0.000034s\",\"nanos\":34000,\"secs\":0},\"matched_lines\":1,\"matches\":1,\"searches\":1,\"searches_with_match\":1}},\"type\":\"summary\"}\n",
            output);
    }

    [TestMethod]
    public void Print_FileWithoutMatches_WritesOnlyTheSummary()
    {
        // rg --json zzz a.txt
        string output = Print(
            new SteppingTimeProvider(TimeSpan.FromTicks(14682)),
            PrinterFixture.File("a.txt", 51, TimeSpan.FromTicks(78)));

        Assert.AreEqual(
            "{\"data\":{\"elapsed_total\":{\"human\":\"0.001468s\",\"nanos\":1468200,\"secs\":0},\"stats\":{\"bytes_printed\":0,\"bytes_searched\":51,\"elapsed\":{\"human\":\"0.000008s\",\"nanos\":7800,\"secs\":0},\"matched_lines\":0,\"matches\":0,\"searches\":1,\"searches_with_match\":0}},\"type\":\"summary\"}\n",
            output);
    }

    [TestMethod]
    public void Print_TwoFiles_SumsBytesPrintedWithoutTheEndMessagesInTheSummary()
    {
        // rg --json alpha a.txt b.txt: 462 bytes printed for a.txt and 229 for b.txt.
        FileSearchResult a = PrinterFixture.File(
            "a.txt",
            51,
            default,
            PrinterFixture.Line(1, 0, "alpha beta alpha\n", (0, 5), (11, 16)),
            PrinterFixture.Line(3, 23, "delta alpha\n", (6, 11)));
        FileSearchResult b = PrinterFixture.File("b.txt", 7, default, new SearchedLine(1, 0, [0x61, 0x6c, 0x70, 0x68, 0x61, 0xff, 0x0a], [new MatchSpan(0, 5)]));

        string summary = Print(new SteppingTimeProvider(), a, b).Split('\n')[^2];

        StringAssert.Contains(summary, "\"stats\":{\"bytes_printed\":691,\"bytes_searched\":58,");
        StringAssert.EndsWith(summary, "\"matched_lines\":3,\"matches\":4,\"searches\":2,\"searches_with_match\":2}},\"type\":\"summary\"}");
    }

    [TestMethod]
    public void Print_MatchWithReplacement_WritesTheReplacementBetweenMatchAndStart()
    {
        // rg --json -r X alpha a.txt
        FileSearchResult file = PrinterFixture.Replaced(PrinterFixture.File("a.txt", 51, default, PrinterFixture.Line(3, 23, "delta alpha\n", (6, 11))), "X");

        string match = Print(new SteppingTimeProvider(), file).Split('\n')[1];

        Assert.AreEqual(
            "{\"type\":\"match\",\"data\":{\"path\":{\"text\":\"a.txt\"},\"lines\":{\"text\":\"delta alpha\\n\"},\"line_number\":3,\"absolute_offset\":23,\"submatches\":[{\"match\":{\"text\":\"alpha\"},\"replacement\":{\"text\":\"X\"},\"start\":6,\"end\":11}]}}",
            match);
    }

    [TestMethod]
    public void Print_ElapsedOverOneSecond_SplitsSecondsFromNanoseconds()
    {
        string end = Print(new SteppingTimeProvider(), PrinterFixture.AlphaInC("c.txt") with { SearchElapsed = TimeSpan.FromMilliseconds(2500) }).Split('\n')[2];

        StringAssert.Contains(end, "\"elapsed\":{\"secs\":2,\"nanos\":500000000,\"human\":\"2.500000s\"}");
    }

    [TestMethod]
    public void Print_Null_Throws()
    {
        JsonPrinter printer = new(Stream.Null, TimeProvider.System);

        Assert.ThrowsExactly<ArgumentNullException>(() => printer.Print(null!));
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonPrinter(null!, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonPrinter(Stream.Null, null!));
    }

    [TestMethod]
    public void Statistics_AfterPrint_CountsEveryFile()
    {
        JsonPrinter printer = new(Stream.Null, new SteppingTimeProvider());

        printer.Print(AlphaWithContext());
        printer.Print(PrinterFixture.NothingInB());

        Assert.AreEqual(2L, printer.Statistics.FilesSearched);
        Assert.AreEqual(1L, printer.Statistics.FilesWithMatches);
    }

    private static FileSearchResult AlphaWithContext() => PrinterFixture.File(
        "a.txt",
        51,
        TimeSpan.FromTicks(555),
        PrinterFixture.Line(1, 0, "alpha beta alpha\n", (0, 5), (11, 16)),
        PrinterFixture.Context(2, 17, "bravo\n"),
        PrinterFixture.Line(3, 23, "delta alpha\n", (6, 11)),
        PrinterFixture.Context(4, 35, "tab\there \"q\" \\u\n"));

    private static string Print(TimeProvider timeProvider, params FileSearchResult[] files)
    {
        using MemoryStream stream = new();
        JsonPrinter printer = new(stream, timeProvider);
        foreach (FileSearchResult file in files)
        {
            printer.Print(file);
        }

        printer.Finish();
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
