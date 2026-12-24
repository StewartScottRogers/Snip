using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins <c>--vimgrep</c> against ripgrep 16.0.0, measured on the fixture in <see cref="PrinterFixture"/>.</summary>
[TestClass]
public sealed class StandardPrinterVimgrepTests
{
    // What rg turns on with --vimgrep when no other option says otherwise, but for the path.
    private static readonly StandardPrinterOptions VimgrepDefaults = new() { Vimgrep = true, LineNumber = true, Column = true };

    [TestMethod]
    public void Print_Vimgrep_PrintsTheWholeLineOncePerMatch() =>
        Assert.AreEqual(
            "a.txt:1:1:alpha beta alpha\na.txt:1:12:alpha beta alpha\na.txt:3:7:delta alpha\na.txt:7:1:alpha\n",
            Print(VimgrepDefaults with { WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepWithoutFilename_PrintsLineAndColumn() =>
        Assert.AreEqual(
            "1:1:alpha beta alpha\n1:12:alpha beta alpha\n3:7:delta alpha\n7:1:alpha\n",
            Print(VimgrepDefaults, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepOnlyMatching_PrintsEachMatch() =>
        Assert.AreEqual(
            "a.txt:1:1:alpha\na.txt:1:12:alpha\na.txt:3:7:alpha\na.txt:7:1:alpha\n",
            Print(VimgrepDefaults with { OnlyMatching = true, WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepByteOffset_PrintsEachMatchsOffset() =>
        Assert.AreEqual(
            "a.txt:1:1:0:alpha beta alpha\na.txt:1:12:11:alpha beta alpha\na.txt:3:7:31:delta alpha\na.txt:7:1:54:alpha\n",
            Print(VimgrepDefaults with { ByteOffset = true, WithFilename = true }, AlphaInA()));

    [TestMethod]
    public void Print_VimgrepReplace_ColumnsFollowTheReplacedLine() =>
        Assert.AreEqual(
            "a.txt:1:1:Y beta Y\na.txt:1:8:Y beta Y\na.txt:3:7:delta Y\na.txt:7:1:Y\n",
            Print(VimgrepDefaults with { WithFilename = true }, Replaced(AlphaInA(), "Y")));

    [TestMethod]
    public void Print_VimgrepContext_PrintsContextLinesWithoutAColumn() =>
        Assert.AreEqual(
            "a.txt-2-  gamma\na.txt:3:1:delta alpha\na.txt-4-epsilon\n",
            Print(
                VimgrepDefaults with { WithFilename = true, ContextRequested = true },
                File("a.txt", 60, default, Context(2, 17, "  gamma\n"), Line(3, 25, "delta alpha\n", (0, 5)), Context(4, 37, "epsilon\n"))));

    [TestMethod]
    public void Print_VimgrepNull_EndsThePathWithNul() =>
        Assert.AreEqual("sub/c.txt\01:1:alpha\n", Print(VimgrepDefaults with { WithFilename = true, Null = true }, AlphaInC()));

    [TestMethod]
    [DataRow(true, false, "1:alpha beta alpha\n1:alpha beta alpha\n3:delta alpha\n7:alpha\n", DisplayName = "--vimgrep -I --no-column")]
    [DataRow(false, true, "1:alpha beta alpha\n12:alpha beta alpha\n7:delta alpha\n1:alpha\n", DisplayName = "--vimgrep -I -N")]
    [DataRow(false, false, "alpha beta alpha\nalpha beta alpha\ndelta alpha\nalpha\n", DisplayName = "--vimgrep -I -N --no-column")]
    public void Print_VimgrepWithAFieldTurnedOff_LeavesItOut(bool lineNumber, bool column, string expected) =>
        Assert.AreEqual(expected, Print(new StandardPrinterOptions { Vimgrep = true, LineNumber = lineNumber, Column = column }, AlphaInA()));
}
