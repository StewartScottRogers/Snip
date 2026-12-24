using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>
/// Pins how lines end under <c>--crlf</c> against ripgrep 16.0.0: a line printed as it is keeps its own ending, and every line
/// the printer ends itself gets a carriage return and a line feed.
/// </summary>
[TestClass]
public sealed class StandardPrinterCrlfTests
{
    private static readonly StandardPrinterOptions Crlf = new() { LineEnding = "\r\n"u8.ToArray() };

    private static readonly ColourSpecs Defaults = ColourSpecs.Default(isWindows: true);

    // One line ends in CR LF, one in LF and the last in nothing.
    private static FileSearchResult Mixed => File(
        "m.txt", 19, default, Line(1, 0, "  hello\r\n", (2, 7)), Line(2, 9, "hello\n", (0, 5)), Line(3, 15, "hello", (0, 5)));

    [TestMethod]
    public void Print_WholeLines_KeepTheirOwnEnding() =>
        Assert.AreEqual("  hello\r\nhello\nhello\r\n", Print(Crlf, Mixed));

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Print_OnlyMatching_EndsEachMatchWithCrlf(bool crossLines) =>
        Assert.AreEqual("hello\r\nhello\r\nhello\r\n", Print(Crlf with { OnlyMatching = true, MatchesCrossLines = crossLines }, Mixed));

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Print_Colour_EndsEachLineWithCrlfOutsideTheHighlight(bool crossLines)
    {
        StandardPrinterOptions plain = Crlf with { Colours = Defaults, MatchesCrossLines = crossLines };
        StandardPrinterOptions highlighted = plain with { Colours = Defaults.Apply(UserColourSpec.Parse("highlight:bg:yellow")) };

        Assert.AreEqual("  \e[0m\e[1m\e[31mhello\e[0m\r\n\e[0m\e[1m\e[31mhello\e[0m\r\n\e[0m\e[1m\e[31mhello\e[0m\r\n", Print(plain, Mixed));
        Assert.AreEqual(
            "\e[0m\e[43m  \e[0m\e[1m\e[31mhello\e[0m\e[43m\e[0m\r\n"
            + "\e[0m\e[43m\e[0m\e[1m\e[31mhello\e[0m\e[43m\e[0m\r\n"
            + "\e[0m\e[43m\e[0m\e[1m\e[31mhello\e[0m\e[43m\e[0m\r\n",
            Print(highlighted, Mixed));
    }

    [TestMethod]
    public void Print_VimgrepAcrossLines_EndsEachLineWithCrlf() =>
        Assert.AreEqual("  hello\r\nhello\r\nhello\r\n", Print(Crlf with { Vimgrep = true, MatchesCrossLines = true }, Mixed));

    [TestMethod]
    public void Print_MaxColumns_EndsTheMessageWithCrlf() =>
        Assert.AreEqual("[Omitted long matching line]\r\n[Omitted long matching line]\r\nhello\r\n", Print(Crlf with { MaxColumns = 5 }, Mixed));

    [TestMethod]
    public void Print_Trim_KeepsTheCarriageReturnThatEndsABlankLine() =>
        Assert.AreEqual("\r\nhello\r\n", Print(Crlf with { Trim = true }, File("t.txt", 13, default, Line(1, 0, "  \r\n", (0, 0)), Line(2, 4, "  hello\r\n", (2, 7)))));

    [TestMethod]
    public void Print_HeadingsSeparatorsCountsAndPaths_EndWithCrlf()
    {
        FileSearchResult gap = File("g.txt", 9, default, Line(1, 0, "a\n", (0, 1)), Line(3, 4, "a\n", (0, 1)));

        Assert.AreEqual(
            "g.txt\r\na\n--\r\na\n\r\ng.txt\r\na\n--\r\na\n",
            Print(Crlf with { WithFilename = true, Heading = true, ContextRequested = true }, gap, gap));
        Assert.AreEqual("g.txt:2\r\n", Print(Crlf with { WithFilename = true, Mode = OutputMode.Count }, gap));
        Assert.AreEqual("g.txt\r\n", Print(Crlf with { Mode = OutputMode.FilesWithMatches }, gap));
        Assert.AreEqual("g.txt\0", Print(Crlf with { Mode = OutputMode.FilesWithMatches, Null = true }, gap));
    }
}
