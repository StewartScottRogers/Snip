using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins <c>--vimgrep</c> against ripgrep 16.0.0, measured on the fixture in <see cref="PrinterFixture"/>.</summary>
[TestClass]
public sealed class StandardPrinterVimgrepTests
{
    [TestMethod]
    public void Print_Vimgrep_PrintsTheWholeLineOncePerMatch() =>
        Assert.AreEqual(
            "a.txt:1:1:alpha beta alpha\na.txt:1:12:alpha beta alpha\na.txt:3:7:delta alpha\na.txt:7:1:alpha\n",
            Print(new StandardPrinterOptions { Vimgrep = true, WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepWithoutFilename_StillPrintsLineAndColumn() =>
        Assert.AreEqual(
            "1:1:alpha beta alpha\n1:12:alpha beta alpha\n3:7:delta alpha\n7:1:alpha\n",
            Print(new StandardPrinterOptions { Vimgrep = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepOnlyMatching_PrintsEachMatch() =>
        Assert.AreEqual(
            "a.txt:1:1:alpha\na.txt:1:12:alpha\na.txt:3:7:alpha\na.txt:7:1:alpha\n",
            Print(new StandardPrinterOptions { Vimgrep = true, OnlyMatching = true, WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepByteOffset_PrintsEachMatchsOffset() =>
        Assert.AreEqual(
            "a.txt:1:1:0:alpha beta alpha\na.txt:1:12:11:alpha beta alpha\na.txt:3:7:31:delta alpha\na.txt:7:1:54:alpha\n",
            Print(new StandardPrinterOptions { Vimgrep = true, ByteOffset = true, WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepReplace_ColumnsFollowTheReplacedLine() =>
        Assert.AreEqual(
            "a.txt:1:1:Y beta Y\na.txt:1:8:Y beta Y\na.txt:3:7:delta Y\na.txt:7:1:Y\n",
            Print(new StandardPrinterOptions { Vimgrep = true, WithFilename = true }, Replaced(AlphaInA(), "Y")));

    [TestMethod]
    public void Print_VimgrepContext_PrintsContextLinesWithoutAColumn() =>
        Assert.AreEqual(
            "a.txt-2-  gamma\na.txt:3:1:delta alpha\na.txt-4-epsilon\n",
            Print(
                new StandardPrinterOptions { Vimgrep = true, WithFilename = true, ContextRequested = true },
                File("a.txt", 60, default, Context(2, 17, "  gamma\n"), Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));

    [TestMethod]
    public void Print_VimgrepNull_EndsThePathWithNul() =>
        Assert.AreEqual("sub/c.txt\01:1:alpha\n", Print(new StandardPrinterOptions { Vimgrep = true, WithFilename = true, Null = true }, AlphaInC()));
}
