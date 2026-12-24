using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>
/// Pins the lines of matches that cross lines (<c>-U</c>), which reach the printer together, and NUL-terminated records
/// (<c>--null-data</c>) against ripgrep 16.0.0.
/// </summary>
[TestClass]
public sealed class StandardPrinterBlockTests
{
    private static readonly StandardPrinterOptions AcrossLines = new() { MatchesCrossLines = true, LineNumber = true };

    private static readonly ColourSpecs Defaults = ColourSpecs.Default(isWindows: true);

    // "one\nbeta x" in lines 3 and 4 of a.txt.
    private static SearchedLine OneBetaX => Block(3, 9, "two one\nbeta x\n", (4, 14));

    // "b\n \tb" in lines 2 and 3 of a file of indented lines.
    private static SearchedLine Indented => Block(2, 2, "  a b\n \tb c\n", (4, 9));

    [TestMethod]
    public void Print_WithoutMatches_NumbersEachLine() =>
        Assert.AreEqual("3:9:two one\n4:17:beta x\n", Print(AcrossLines with { ByteOffset = true }, One(Block(3, 9, "two one\nbeta x"))));

    [TestMethod]
    public void Print_Column_CountsFromTheFirstLineOnEveryLine() =>
        Assert.AreEqual("3:5:9:two one\n4:5:17:beta x\n", Print(AcrossLines with { Column = true, ByteOffset = true }, One(OneBetaX)));

    [TestMethod]
    [DataRow(false, "3:[Omitted long matching line]\n4:[Omitted long matching line]\n")]
    [DataRow(true, "3:two  [... omitted end of long line]\n4:beta [... omitted end of long line]\n")]
    public void Print_MaxColumns_ShortensEachLine(bool preview, string expected) =>
        Assert.AreEqual(expected, Print(AcrossLines with { MaxColumns = 4, MaxColumnsPreview = preview }, One(OneBetaX)));

    [TestMethod]
    [DataRow(false, "3:[Omitted long matching line]\n4:[Omitted long matching line]\n")]
    [DataRow(true, "3:on [... 0 more matches]\n4:be [... 0 more matches]\n")]
    public void Print_OnlyMatchingMaxColumns_ShortensEachPart(bool preview, string expected) =>
        Assert.AreEqual(expected, Print(AcrossLines with { OnlyMatching = true, MaxColumns = 2, MaxColumnsPreview = preview }, One(OneBetaX)));

    [TestMethod]
    public void Print_ColumnMaxColumns_NamesTheMatches() =>
        Assert.AreEqual("3:5:[Omitted long line with 1 matches]\n4:5:beta x\n", Print(AcrossLines with { Column = true, MaxColumns = 7 }, One(OneBetaX)));

    [TestMethod]
    public void Print_Trim_LeavesOutWhiteSpaceThatStartsALine()
    {
        Assert.AreEqual("2:a b\n3:b c\n", Print(AcrossLines with { Trim = true }, One(Indented)));
        Assert.AreEqual("2:b\n3:b\n", Print(AcrossLines with { Trim = true, OnlyMatching = true }, One(Indented)));
        Assert.AreEqual("2:5:a b\n", Print(AcrossLines with { Trim = true, Vimgrep = true, Column = true }, One(Indented)));
        Assert.AreEqual("2:5:a b\n3:5:b c\n", Print(AcrossLines with { Trim = true, Column = true }, One(Indented)));
    }

    [TestMethod]
    public void Print_OnlyMatching_PrintsThePartOfEachMatchInEachLine() =>
        Assert.AreEqual(
            "1:0:one\n2:0:b\n2:7:a\n3:7:t\n",
            Print(AcrossLines with { OnlyMatching = true, ByteOffset = true }, One(Block(1, 0, "one\nbeta\ntwo\n", (0, 5), (6, 6), (7, 10), (12, 12)))));

    [TestMethod]
    public void Print_Vimgrep_PrintsTheFirstLineOfEachMatch() =>
        Assert.AreEqual(
            "1:4:one\n2:1:beta\n2:5:beta\n",
            Print(AcrossLines with { Vimgrep = true, Column = true }, One(Block(1, 0, "one\nbeta\n", (3, 4), (4, 5), (8, 9), (9, 9)))));

    [TestMethod]
    public void Print_VimgrepMaxColumns_GoesOnToTheNextLineUntilOneIsShortEnough() =>
        Assert.AreEqual(
            "1:3:one\n3:7:[Omitted long line with 2 matches]\n4:1:[Omitted long line with 2 matches]\n",
            Print(AcrossLines with { Vimgrep = true, Column = true, MaxColumns = 3 }, One(Block(1, 0, "one\nbeta\ntwo one\nbeta x\n", (2, 5), (15, 18)))));

    [TestMethod]
    public void Print_Colours_ColourThePartOfAMatchInEachLine()
    {
        StandardPrinterOptions plain = AcrossLines with { LineNumber = false, Colours = Defaults };
        StandardPrinterOptions highlighted = plain with { Colours = Defaults.Apply([UserColourSpec.Parse("highlight:bg:yellow")]) };
        FileSearchResult file = One(Block(3, 9, "two one\nbeta x\n", (4, 9)));

        Assert.AreEqual("two \e[0m\e[1m\e[31mone\e[0m\n\e[0m\e[1m\e[31mb\e[0meta x\n", Print(plain, file));
        Assert.AreEqual(
            "\e[0m\e[43mtwo \e[0m\e[1m\e[31mone\e[0m\e[43m\e[0m\n\e[0m\e[43m\e[0m\e[1m\e[31mb\e[0m\e[43meta x\e[0m\n",
            Print(highlighted, file));
        Assert.AreEqual("\e[0m\e[32m3\e[0m:\e[0m5\e[0m:two \e[0m\e[1m\e[31mone\e[0m\n", Print(plain with { LineNumber = true, Vimgrep = true, Column = true }, file));
    }

    [TestMethod]
    public void Print_VimgrepTrimOfAMatchInTheWhiteSpaceTrimmed_ColoursNothing() =>
        Assert.AreEqual("\e[0m\e[32m1\e[0m:\e[0m1\e[0m:a\n", Print(AcrossLines with { Vimgrep = true, Column = true, Trim = true, Colours = Defaults }, One(Block(1, 0, "  a\n", (0, 1)))));

    [TestMethod]
    public void Print_LastLineWithoutATerminator_IsEnded()
    {
        FileSearchResult file = One(Block(1, 0, "one\nbeta", (2, 5), (7, 8)));

        Assert.AreEqual("1:e\n2:b\n2:a\n", Print(AcrossLines with { OnlyMatching = true }, file));
        Assert.AreEqual("1:3:one\n2:4:beta\n", Print(AcrossLines with { Vimgrep = true, Column = true }, file));
    }

    [TestMethod]
    public void Print_Replacement_PrintsTheLinesThatAreLeft()
    {
        FileSearchResult file = Replaced(One(Block(1, 0, "one\nbeta\n", (0, 5))), string.Empty);

        Assert.AreEqual("1:eta\n", Print(AcrossLines, file));
    }

    [TestMethod]
    public void Print_BlocksWithContext_BreaksOnlyWhereLinesAreMissing() =>
        Assert.AreEqual(
            "1:one\n2:beta\n3-x\n--\n9:y\n",
            Print(AcrossLines with { ContextRequested = true }, File("a.txt", 9, default, Block(1, 0, "one\nbeta\n", (0, 8)), Context(3, 9, "x\n"), Block(9, 30, "y\n", (0, 1)))));

    [TestMethod]
    public void Print_Count_CountsMatchesOnlyWhenTheyMayCrossLines()
    {
        FileSearchResult file = One(Block(1, 0, "one\nbeta\n", (0, 1), (4, 5), (6, 7)));

        Assert.AreEqual("3\n", Print(AcrossLines with { Mode = OutputMode.Count }, file));
        Assert.AreEqual("2\n", Print(new StandardPrinterOptions { Mode = OutputMode.Count }, file));
        Assert.AreEqual(2L, file.Totals.MatchedLines);
    }

    [TestMethod]
    public void Print_NulTerminator_EndsEveryLineWithNul()
    {
        StandardPrinterOptions records = new() { LineEnding = [0], WithFilename = true };
        FileSearchResult file = File("n.txt", 9, default, Line(1, 0, "one\0", (0, 1)), Line(3, 8, "two\nx", (0, 1)));

        Assert.AreEqual("n.txt:one\0n.txt:two\nx\0", Print(records, file));
        Assert.AreEqual("n.txt\0one\0--\0two\nx\0\0n.txt\0one\0--\0two\nx\0", Print(records with { Heading = true, ContextRequested = true }, file, file));
        Assert.AreEqual("n.txt:o\0n.txt:t\0", Print(records with { OnlyMatching = true }, file));
        Assert.AreEqual("n.txt:2\0", Print(records with { Mode = OutputMode.Count }, file));
        Assert.AreEqual("n.txt\0", Print(records with { Mode = OutputMode.FilesWithMatches }, file));
    }

    private static FileSearchResult One(SearchedLine block) => File("a.txt", 60, default, block);

    private static SearchedLine Block(long number, long offset, string text, params (int Start, int End)[] matches) =>
        Line(number, offset, text, matches) with { LineCount = text.TrimEnd('\n').Split('\n').Length };
}
