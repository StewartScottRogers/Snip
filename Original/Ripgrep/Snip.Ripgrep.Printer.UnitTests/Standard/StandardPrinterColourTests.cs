using Snip.Ripgrep.Printer.Colours;
using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>
/// Pins the standard and summary printers' colour escape sequences against rg 16.0.0 on Windows (paths cyan), measured with
/// <c>rg --color=always</c> on a.txt (<c>say hello world</c>, <c>nothing here</c>, <c>hello again hello</c>) and b.txt
/// (<c>one</c>, <c>two hello</c>, <c>three</c>), searched for <c>hello</c>.
/// </summary>
[TestClass]
public sealed class StandardPrinterColourTests
{
    private static readonly ColourSpecs Defaults = ColourSpecs.Default(isWindows: true);

    private static StandardPrinterOptions Coloured => new() { Colours = Defaults };

    [TestMethod]
    public void Print_LineNumberAndColumn_ColoursEachFieldAndMatch() =>
        // rg --color=always -n --column hello a.txt
        Assert.AreEqual(
            "\e[0m\e[32m1\e[0m:\e[0m5\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + "\e[0m\e[32m3\e[0m:\e[0m1\e[0m:\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Coloured with { LineNumber = true, Column = true }, HelloInA()));

    [TestMethod]
    public void Print_MatchAndHighlightColours_WrapTheLineInTheHighlight() =>
        // rg --color=always -n --column --colors match:fg:green --colors highlight:bg:yellow hello a.txt
        Assert.AreEqual(
            "\e[0m\e[32m1\e[0m:\e[0m5\e[0m:\e[0m\e[43msay \e[0m\e[1m\e[32mhello\e[0m\e[43m world\e[0m\n"
            + "\e[0m\e[32m3\e[0m:\e[0m1\e[0m:\e[0m\e[43m\e[0m\e[1m\e[32mhello\e[0m\e[43m again \e[0m\e[1m\e[32mhello\e[0m\e[43m\e[0m\n",
            Print(
                new StandardPrinterOptions { LineNumber = true, Column = true, Colours = Defaults.Apply([UserColourSpec.Parse("match:fg:green"), UserColourSpec.Parse("highlight:bg:yellow")]) },
                HelloInA()));

    [TestMethod]
    public void Print_WithFilename_ColoursThePath() =>
        // rg --color=always hello b.txt a.txt
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m:two \e[0m\e[1m\e[31mhello\e[0m\n"
            + "\e[0m\e[36ma.txt\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Coloured with { WithFilename = true }, HelloInB(), HelloInA()));

    [TestMethod]
    public void Print_Heading_ColoursTheHeadingOnly() =>
        // rg --color=always --heading hello a.txt b.txt
        Assert.AreEqual(
            "\e[0m\e[36ma.txt\e[0m\nsay \e[0m\e[1m\e[31mhello\e[0m world\n\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n"
            + "\n\e[0m\e[36mb.txt\e[0m\ntwo \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Coloured with { WithFilename = true, Heading = true }, HelloInA(), HelloInB()));

    [TestMethod]
    public void Print_ContextLines_ColourTheirFieldsButNotTheirContent() =>
        // rg --color=always -A1 -n -H hello b.txt
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m:\e[0m\e[32m2\e[0m:two \e[0m\e[1m\e[31mhello\e[0m\n\e[0m\e[36mb.txt\e[0m-\e[0m\e[32m3\e[0m-three\n",
            Print(
                Coloured with { WithFilename = true, LineNumber = true, ContextRequested = true },
                File("b.txt", 18, default, Line(2, 4, "two hello\n", (4, 9)), Context(3, 14, "three\n"))));

    [TestMethod]
    public void Print_ByteOffset_UsesTheColumnColour() =>
        // rg --color=always -b --colors column:fg:red --colors line:fg:blue -n hello a.txt
        Assert.AreEqual(
            "\e[0m\e[34m1\e[0m:\e[0m\e[31m0\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + "\e[0m\e[34m3\e[0m:\e[0m\e[31m29\e[0m:\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(
                new StandardPrinterOptions { LineNumber = true, ByteOffset = true, Colours = Defaults.Apply([UserColourSpec.Parse("column:fg:red"), UserColourSpec.Parse("line:fg:blue")]) },
                HelloInA()));

    [TestMethod]
    public void Print_OnlyMatching_ColoursEachMatch()
    {
        // rg --color=always -o hello a.txt; then with --colors highlight:bg:yellow and with -r XX
        Assert.AreEqual(string.Concat(Enumerable.Repeat("\e[0m\e[1m\e[31mhello\e[0m\n", 3)), Print(Coloured with { OnlyMatching = true }, HelloInA()));
        ColourSpecs highlighted = Defaults.Apply(UserColourSpec.Parse("highlight:bg:yellow"));
        Assert.AreEqual(
            string.Concat(Enumerable.Repeat("\e[0m\e[43m\e[0m\e[1m\e[31mXX\e[0m\e[43m\e[0m\n", 3)),
            Print(new StandardPrinterOptions { OnlyMatching = true, Colours = highlighted }, Replaced(HelloInA(), "XX")));
    }

    [TestMethod]
    public void Print_Vimgrep_ColoursOnlyTheMatchEachLineIsFor() =>
        // rg --color=always --vimgrep hello a.txt
        Assert.AreEqual(
            "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m1\e[0m:\e[0m5\e[0m:say \e[0m\e[1m\e[31mhello\e[0m world\n"
            + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m3\e[0m:\e[0m1\e[0m:\e[0m\e[1m\e[31mhello\e[0m again hello\n"
            + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m3\e[0m:\e[0m13\e[0m:hello again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Coloured with { WithFilename = true, Vimgrep = true, LineNumber = true, Column = true }, HelloInA()));

    [TestMethod]
    public void Print_Replace_ColoursTheReplacement() =>
        // rg --color=always -r XX -n hello a.txt
        Assert.AreEqual(
            "\e[0m\e[32m1\e[0m:say \e[0m\e[1m\e[31mXX\e[0m world\n\e[0m\e[32m3\e[0m:\e[0m\e[1m\e[31mXX\e[0m again \e[0m\e[1m\e[31mXX\e[0m\n",
            Print(Coloured with { LineNumber = true }, Replaced(HelloInA(), "XX")));

    [TestMethod]
    public void Print_AdjacentAndEmptyMatches_ColourAsOneRun()
    {
        // rg --color=always hello e.txt (hellohello x); rg --color=always --colors highlight:bg:red 'x*' e.txt
        Assert.AreEqual(
            "\e[0m\e[1m\e[31mhellohello\e[0m x\n",
            Print(Coloured, File("e.txt", 13, default, Line(1, 0, "hellohello x\n", (0, 5), (5, 10)))));
        ColourSpecs highlighted = Defaults.Apply(UserColourSpec.Parse("highlight:bg:red"));
        Assert.AreEqual(
            "\e[0m\e[41mhellohello \e[0m\e[1m\e[31mx\e[0m\e[41m\e[0m\n\e[0m\e[41mab\e[0m\n",
            Print(
                new StandardPrinterOptions { Colours = highlighted },
                File("e.txt", 16, default, Line(1, 0, "hellohello x\n", (0, 0), (5, 5), (11, 12)), Line(2, 13, "ab\n", (0, 0), (1, 1)))));
    }

    [TestMethod]
    public void Print_OnlyMatchingEmptyMatches_WritesEmptyLines() =>
        // rg --color=always -o 'x*' on "ab": each empty match is an empty line, with no escape sequence.
        Assert.AreEqual("\n\n", Print(Coloured with { OnlyMatching = true }, File("e.txt", 3, default, Line(1, 0, "ab\n", (0, 0), (1, 1)))));

    [TestMethod]
    public void Print_TrimOfAWhitespaceLineWithoutTerminator_WritesAnEmptyLine()
    {
        Assert.AreEqual("\n", Print(new StandardPrinterOptions { Trim = true }, File("w.txt", 2, default, Line(1, 0, " \t"))));
        Assert.AreEqual("\n", Print(Coloured with { Trim = true }, File("w.txt", 2, default, Line(1, 0, " \t", (2, 2)))));
    }

    [TestMethod]
    public void Print_MatchColourNone_WritesTheLinePlain()
    {
        // rg --color=always --colors match:none --colors highlight:bg:red --column hello a.txt
        ColourSpecs specs = Defaults.Apply([UserColourSpec.Parse("match:none"), UserColourSpec.Parse("highlight:bg:red")]);
        Assert.AreEqual(
            "\e[0m\e[32m1\e[0m:\e[0m5\e[0m:say hello world\n\e[0m\e[32m3\e[0m:\e[0m1\e[0m:hello again hello\n",
            Print(new StandardPrinterOptions { LineNumber = true, Column = true, Colours = specs }, HelloInA()));

        // rg --color=always --colors path:none --colors match:none hello a.txt
        specs = Defaults.Apply([UserColourSpec.Parse("path:none"), UserColourSpec.Parse("match:none")]);
        Assert.AreEqual("\e[0ma.txt\e[0m:say hello world\n\e[0ma.txt\e[0m:hello again hello\n", Print(new StandardPrinterOptions { WithFilename = true, Colours = specs }, HelloInA()));
    }

    [TestMethod]
    public void Print_TrimAndNull_KeepTheColours()
    {
        // rg --color=always --trim hello c.txt (line 7 is "  hello trim"); rg --color=always -0 -H hello a.txt
        Assert.AreEqual(
            "\e[0m\e[1m\e[31mhello\e[0m trim\n",
            Print(Coloured with { Trim = true }, File("c.txt", 13, default, Line(7, 0, "  hello trim\n", (2, 7)))));
        Assert.AreEqual(
            "\e[0m\e[36ma.txt\e[0m\0say \e[0m\e[1m\e[31mhello\e[0m world\n\e[0m\e[36ma.txt\e[0m\0\e[0m\e[1m\e[31mhello\e[0m again \e[0m\e[1m\e[31mhello\e[0m\n",
            Print(Coloured with { WithFilename = true, Null = true }, HelloInA()));
    }

    [TestMethod]
    public void Print_MaxColumns_CountsTheLinesMatches()
    {
        // rg --color=always -M 10 hello a.txt; then with --colors match:none; then -M 3 --vimgrep
        Assert.AreEqual("[Omitted long line with 1 matches]\n[Omitted long line with 2 matches]\n", Print(Coloured with { MaxColumns = 10 }, HelloInA()));
        Assert.AreEqual(
            "[Omitted long matching line]\n[Omitted long matching line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 10, Colours = Defaults.Apply(UserColourSpec.Parse("match:none")) }, HelloInA()));
        Assert.AreEqual(
            "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m1\e[0m:\e[0m5\e[0m:[Omitted long line with 1 matches]\n"
            + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m3\e[0m:\e[0m1\e[0m:[Omitted long line with 2 matches]\n"
            + "\e[0m\e[36ma.txt\e[0m:\e[0m\e[32m3\e[0m:\e[0m13\e[0m:[Omitted long line with 2 matches]\n",
            Print(Coloured with { MaxColumns = 3, WithFilename = true, Vimgrep = true, LineNumber = true, Column = true }, HelloInA()));
    }

    [TestMethod]
    public void Print_MaxColumnsWithoutColour_CountsMatchesOnlyWhenEachMatchIsFound()
    {
        // rg -M 10 --column hello a.txt; rg -M 10 --max-columns-preview --column hello a.txt
        Assert.AreEqual(
            "1:5:[Omitted long line with 1 matches]\n3:1:[Omitted long line with 2 matches]\n",
            Print(new StandardPrinterOptions { MaxColumns = 10, LineNumber = true, Column = true }, HelloInA()));
        Assert.AreEqual(
            "1:5:say hello  [... 0 more matches]\n3:1:hello agai [... 1 more match]\n",
            Print(new StandardPrinterOptions { MaxColumns = 10, MaxColumnsPreview = true, LineNumber = true, Column = true }, HelloInA()));
    }

    [TestMethod]
    public void Print_MaxColumnsPreview_ColoursTheMatchesInThePreview()
    {
        // rg --color=always -M 10 --max-columns-preview hello a.txt; then with --colors highlight:bg:yellow
        Assert.AreEqual(
            "say \e[0m\e[1m\e[31mhello\e[0m  [... 0 more matches]\n\e[0m\e[1m\e[31mhello\e[0m agai [... 1 more match]\n",
            Print(Coloured with { MaxColumns = 10, MaxColumnsPreview = true }, HelloInA()));
        Assert.AreEqual(
            "\e[0m\e[43msay \e[0m\e[1m\e[31mhello\e[0m\e[43m \e[0m [... 0 more matches]\n\e[0m\e[43m\e[0m\e[1m\e[31mhello\e[0m\e[43m agai\e[0m [... 1 more match]\n",
            Print(new StandardPrinterOptions { MaxColumns = 10, MaxColumnsPreview = true, Colours = Defaults.Apply(UserColourSpec.Parse("highlight:bg:yellow")) }, HelloInA()));

        // rg --color=always -M 3 -o --max-columns-preview hello a.txt
        Assert.AreEqual(
            string.Concat(Enumerable.Repeat("\e[0m\e[1m\e[31mhel\e[0m [... 0 more matches]\n", 3)),
            Print(Coloured with { MaxColumns = 3, MaxColumnsPreview = true, OnlyMatching = true }, HelloInA()));
    }

    [TestMethod]
    public void Print_MaxColumnsPreviewOfAContextLine_WritesItPlain() =>
        // rg --color=always -M 12 --max-columns-preview -C1 hello d.txt
        Assert.AreEqual(
            "a \e[0m\e[1m\e[31mhello\e[0m b\nthis is a lo [... omitted end of long line]\n",
            Print(
                Coloured with { MaxColumns = 12, MaxColumnsPreview = true, ContextRequested = true },
                File("d.txt", 37, default, Line(1, 0, "a hello b\n", (2, 7)), Context(2, 10, "this is a long context line\n"))));

    [TestMethod]
    public void Print_Summaries_ColourThePath()
    {
        // rg --color=always -l hello a.txt b.txt; rg --color=always -c hello a.txt b.txt
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m\n\e[0m\e[36ma.txt\e[0m\n",
            Print(Coloured with { Mode = OutputMode.FilesWithMatches }, HelloInB(), HelloInA()));
        Assert.AreEqual(
            "\e[0m\e[36mb.txt\e[0m:1\n\e[0m\e[36ma.txt\e[0m:2\n",
            Print(Coloured with { Mode = OutputMode.Count, WithFilename = true }, HelloInB(), HelloInA()));
    }

    [TestMethod]
    public void Print_Stats_CountsNoEscapeSequenceAsBytesPrinted()
    {
        // rg --color=always --stats hello a.txt: "34 bytes printed", the text without its escape sequences.
        string output = Print(Coloured with { Stats = true }, HelloInA());
        StringAssert.Contains(output, "\n34 bytes printed\n");
    }

    /// <summary>a.txt searched for <c>hello</c>: lines 1 and 3 match, 3 matches, 47 bytes.</summary>
    internal static FileSearchResult HelloInA() => File(
        "a.txt",
        47,
        default,
        Line(1, 0, "say hello world\n", (4, 9)),
        Line(3, 29, "hello again hello\n", (0, 5), (12, 17)));

    /// <summary>b.txt searched for <c>hello</c>: line 2 matches.</summary>
    internal static FileSearchResult HelloInB() => File("b.txt", 20, default, Line(2, 4, "two hello\n", (4, 9)));
}
