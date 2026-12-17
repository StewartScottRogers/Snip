using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins the standard printer's lines against ripgrep 16.0.0, measured on the fixture in <see cref="PrinterFixture"/>.</summary>
[TestClass]
public sealed class StandardPrinterLineTests
{
    private static readonly StandardPrinterOptions WithPath = new() { WithFilename = true };

    [TestMethod]
    public void Print_WithoutFilename_PrintsTheMatchingLines() =>
        Assert.AreEqual("alpha beta alpha\ndelta alpha\nalpha\n", Print(new StandardPrinterOptions(), AlphaInA()));

    [TestMethod]
    public void Print_WithFilename_PrefixesEachLineWithItsPath() =>
        Assert.AreEqual("a.txt:alpha beta alpha\na.txt:delta alpha\na.txt:alpha\n", Print(WithPath, AlphaInA(), NothingInB()));

    [TestMethod]
    public void Print_LineNumberColumnAndByteOffset_PrintsEachFieldInOrder() =>
        Assert.AreEqual(
            "a.txt:1:1:0:alpha beta alpha\na.txt:3:7:25:delta alpha\na.txt:7:1:54:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, LineNumber = true, Column = true, ByteOffset = true }, AlphaInA()));

    [TestMethod]
    public void Print_Heading_PrintsThePathAboveEachFileAndABlankLineBetween() =>
        Assert.AreEqual(
            "a.txt\n1:alpha beta alpha\n3:delta alpha\n7:alpha\n\nsub/c.txt\n1:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, Heading = true, LineNumber = true }, AlphaInA(), NothingInB(), AlphaInC()));

    [TestMethod]
    public void Print_HeadingWithNull_EndsThePathWithNul() =>
        Assert.AreEqual(
            "a.txt\0alpha beta alpha\ndelta alpha\nalpha\n\nsub/c.txt\0alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, Heading = true, Null = true }, AlphaInA(), AlphaInC()));

    [TestMethod]
    public void Print_NoHeadingWithoutContext_PrintsNoSeparatorBetweenFiles() =>
        Assert.AreEqual("sub/c.txt:alpha\na.txt:alpha beta alpha\na.txt:delta alpha\na.txt:alpha\n", Print(WithPath, AlphaInC(), AlphaInA()));

    [TestMethod]
    public void Print_OnlyMatching_PrintsEachMatchOnItsOwnLine() =>
        Assert.AreEqual("1:alpha\n1:alpha\n3:alpha\n7:alpha\n", Print(new StandardPrinterOptions { OnlyMatching = true, LineNumber = true }, AlphaInA()));

    [TestMethod]
    public void Print_OnlyMatchingWithColumnAndByteOffset_PrintsEachMatchsOwnColumnAndOffset() =>
        Assert.AreEqual(
            "1:1:0:alpha\n1:12:11:alpha\n3:7:31:alpha\n7:1:54:alpha\n",
            Print(new StandardPrinterOptions { OnlyMatching = true, LineNumber = true, Column = true, ByteOffset = true }, AlphaInA()));

    [TestMethod]
    public void Print_Replace_ReplacesEachMatchInTheLine() =>
        Assert.AreEqual("X beta X\ndelta X\nX\n", Print(new StandardPrinterOptions(), Replaced(AlphaInA(), "X")));

    [TestMethod]
    public void Print_ReplaceWithOnlyMatching_PrintsEachReplacement() =>
        Assert.AreEqual("1:X\n1:X\n3:X\n7:X\n", Print(new StandardPrinterOptions { OnlyMatching = true, LineNumber = true }, Replaced(AlphaInA(), "X")));

    [TestMethod]
    public void Print_MaxColumns_OmitsLongerLines() =>
        Assert.AreEqual(
            "[Omitted long matching line]\n[Omitted long matching line]\nalpha\n",
            Print(new StandardPrinterOptions { MaxColumns = 8 }, AlphaInA()));

    [TestMethod]
    public void Print_MaxColumnsPreview_PrintsTheStartOfLongerLines() =>
        Assert.AreEqual(
            "1:alpha be [... omitted end of long line]\n3:delta al [... omitted end of long line]\n7:alpha\n",
            Print(new StandardPrinterOptions { MaxColumns = 8, MaxColumnsPreview = true, LineNumber = true }, AlphaInA()));

    [TestMethod]
    public void Print_MaxColumnsCountsTheLineTerminator() =>
        Assert.AreEqual("[Omitted long matching line]\n", Print(new StandardPrinterOptions { MaxColumns = 5 }, AlphaInC()));

    [TestMethod]
    public void Print_MaxColumnsAtTheLineLength_PrintsTheLine() =>
        Assert.AreEqual("alpha\n", Print(new StandardPrinterOptions { MaxColumns = 6 }, AlphaInC()));

    [TestMethod]
    public void Print_MaxColumnsOnlyMatching_ChecksEachMatch()
    {
        Assert.AreEqual("alpha\nalpha\nalpha\nalpha\n", Print(new StandardPrinterOptions { MaxColumns = 8, OnlyMatching = true }, AlphaInA()));
        Assert.AreEqual(
            string.Concat(Enumerable.Repeat("[Omitted long matching line]\n", 4)),
            Print(new StandardPrinterOptions { MaxColumns = 3, OnlyMatching = true }, AlphaInA()));
    }

    [TestMethod]
    public void Print_MaxColumnsPreviewOnlyMatching_CountsNoMoreMatches() =>
        Assert.AreEqual(
            string.Concat(Enumerable.Repeat("alp [... 0 more matches]\n", 4)),
            Print(new StandardPrinterOptions { MaxColumns = 3, MaxColumnsPreview = true, OnlyMatching = true }, AlphaInA()));

    [TestMethod]
    public void Print_MaxColumnsOnlyMatching_KeepsThePrelude() =>
        Assert.AreEqual(
            "1:1:0:[Omitted long matching line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 3, OnlyMatching = true, LineNumber = true, Column = true, ByteOffset = true }, AlphaInC()));

    [TestMethod]
    public void Print_MaxColumnsWithContext_NamesTheOmittedLinesKind()
    {
        FileSearchResult file = File("e.txt", 19, default, Line(1, 0, "alpha\n", (0, 5)), Context(2, 6, "betabetabeta\n"));
        Assert.AreEqual(
            "[Omitted long matching line]\n[Omitted long context line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 5, ContextRequested = true }, file));
        Assert.AreEqual(
            "alpha [... omitted end of long line]\nbetab [... omitted end of long line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 5, MaxColumnsPreview = true, ContextRequested = true }, file));
    }

    [TestMethod]
    public void Print_MaxColumnsPreview_CountsCharactersNotBytes()
    {
        Assert.AreEqual(
            "ééé [... omitted end of long line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 3, MaxColumnsPreview = true }, File("u.txt", 11, default, Line(1, 0, "ééééé\n", (0, 2)))));
        Assert.AreEqual(
            "éé [... omitted end of long line]\n",
            Print(new StandardPrinterOptions { MaxColumns = 4, MaxColumnsPreview = true }, File("u.txt", 5, default, Line(1, 0, "éé\n", (0, 2)))));
        Assert.AreEqual(
            "éé [... 0 more matches]\n",
            Print(new StandardPrinterOptions { MaxColumns = 3, MaxColumnsPreview = true, OnlyMatching = true }, File("u.txt", 5, default, Line(1, 0, "éé\n", (0, 4)))));
    }

    [TestMethod]
    public void Print_Trim_RemovesLeadingWhitespaceButKeepsColumnsAndOffsets()
    {
        FileSearchResult gamma = File("a.txt", 60, default, Line(2, 17, "  gamma\n", (2, 7)));
        FileSearchResult tabbed = File("d.txt", 26, default, Line(2, 18, "\tgamma\r\n", (1, 6)));
        Assert.AreEqual("gamma\n", Print(new StandardPrinterOptions { Trim = true }, gamma));
        Assert.AreEqual(
            "a.txt:2:3:17:gamma\nd.txt:2:2:18:gamma\r\n",
            Print(new StandardPrinterOptions { Trim = true, WithFilename = true, LineNumber = true, Column = true, ByteOffset = true }, gamma, tabbed));
        Assert.AreEqual(
            "2:2:19:gamma\n",
            Print(new StandardPrinterOptions { Trim = true, OnlyMatching = true, LineNumber = true, Column = true, ByteOffset = true }, tabbed));
    }

    [TestMethod]
    public void Print_TrimOfAWhitespaceLine_PrintsAnEmptyLine() =>
        Assert.AreEqual("\n", Print(new StandardPrinterOptions { Trim = true }, File("w.txt", 3, default, Line(1, 0, " \v\f\n", (0, 1)))));

    [TestMethod]
    public void Print_LineWithoutTerminator_GetsOne()
    {
        FileSearchResult file = File("n.txt", 5, default, Line(1, 0, "alpha", (0, 5)));
        Assert.AreEqual("alpha\n", Print(new StandardPrinterOptions(), file));
        Assert.AreEqual("alpha\n", Print(new StandardPrinterOptions { OnlyMatching = true }, file));
    }

    [TestMethod]
    public void Print_Context_MarksContextLinesWithADash() =>
        Assert.AreEqual(
            "2-  gamma\n3:delta alpha\n4-epsilon\n",
            Print(
                new StandardPrinterOptions { LineNumber = true, ContextRequested = true },
                File("a.txt", 60, default, Context(2, 17, "  gamma\n"), Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));

    [TestMethod]
    public void Print_OnlyMatchingWithContext_PrintsContextLinesWhole() =>
        Assert.AreEqual(
            "2-  gamma\n3:delta\n4-epsilon\n",
            Print(
                new StandardPrinterOptions { OnlyMatching = true, LineNumber = true, ContextRequested = true },
                File("a.txt", 60, default, Context(2, 17, "  gamma\n"), Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));

    [TestMethod]
    public void Print_ContextGroups_AreSeparatedByTheContextSeparator()
    {
        Assert.AreEqual("1:alpha beta alpha\n2-  gamma\n--\n6:eta\n7:alpha\n", Print(new StandardPrinterOptions { LineNumber = true, ContextRequested = true }, Groups()));
        Assert.AreEqual(
            "1:alpha beta alpha\n2-  gamma\nXX\n6:eta\n7:alpha\n",
            Print(new StandardPrinterOptions { LineNumber = true, ContextRequested = true, ContextSeparator = "XX"u8.ToArray() }, Groups()));
        Assert.AreEqual(
            "1:alpha beta alpha\n2-  gamma\n6:eta\n7:alpha\n",
            Print(new StandardPrinterOptions { LineNumber = true, ContextRequested = true, ContextSeparator = null }, Groups()));
    }

    [TestMethod]
    public void Print_FieldSeparators_FollowEachField() =>
        Assert.AreEqual(
            "3M1M25Mdelta alpha\n4C37Cepsilon\n",
            Print(
                new StandardPrinterOptions
                {
                    LineNumber = true,
                    Column = true,
                    ByteOffset = true,
                    ContextRequested = true,
                    FieldMatchSeparator = "M"u8.ToArray(),
                    FieldContextSeparator = "C"u8.ToArray(),
                },
                File("a.txt", 60, default, Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));

    [TestMethod]
    public void Print_ContextAcrossFiles_SeparatesFilesWithTheContextSeparatorOrABlankLineUnderHeading()
    {
        FileSearchResult file = File("e.txt", 19, default, Line(1, 0, "alpha\n", (0, 5)), Context(2, 6, "betabetabeta\n"));
        Assert.AreEqual(
            "e.txt:alpha\ne.txt-betabetabeta\n--\nsub/c.txt:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, ContextRequested = true }, file, AlphaInC()));
        Assert.AreEqual(
            "e.txt:alpha\ne.txt-betabetabeta\nsub/c.txt:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, ContextRequested = true, ContextSeparator = null }, file, AlphaInC()));
        Assert.AreEqual(
            "e.txt\nalpha\nbetabetabeta\n\nsub/c.txt\nalpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, Heading = true, ContextRequested = true, ContextSeparator = null }, file, AlphaInC()));
    }

    [TestMethod]
    public void Print_Null_EndsEachPathWithNul()
    {
        Assert.AreEqual(
            "sub/c.txt\01:alpha\na.txt\01:alpha beta alpha\na.txt\03:delta alpha\na.txt\07:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, Null = true, LineNumber = true }, AlphaInC(), AlphaInA()));
        Assert.AreEqual(
            "a.txt\0delta alpha\na.txt\0epsilon\n",
            Print(
                new StandardPrinterOptions { WithFilename = true, Null = true, ContextRequested = true },
                File("a.txt", 60, default, Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));
    }

    [TestMethod]
    public void Print_PathSeparator_ReplacesEachSlash() =>
        Assert.AreEqual("sub:c.txt:alpha\n", Print(new StandardPrinterOptions { WithFilename = true, PathSeparator = (byte)':' }, AlphaInC()));

    [TestMethod]
    public void Print_PathSeparator_ReplacesBackslashesOnlyWhereTheyAreSeparators()
    {
        Assert.AreEqual(
            "sub:c.txt:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, PathSeparator = (byte)':', BackslashIsPathSeparator = true }, AlphaInC("sub\\c.txt")));
        Assert.AreEqual(
            "sub\\c.txt:alpha\n",
            Print(new StandardPrinterOptions { WithFilename = true, PathSeparator = (byte)':', BackslashIsPathSeparator = false }, AlphaInC("sub\\c.txt")));
    }

    private static FileSearchResult Groups() => File(
        "a.txt",
        60,
        default,
        Line(1, 0, "alpha beta alpha\n", (0, 5)),
        Context(2, 17, "  gamma\n"),
        Line(6, 50, "eta\n", (0, 3)),
        Line(7, 54, "alpha\n", (0, 5)));
}
