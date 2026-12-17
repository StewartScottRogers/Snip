using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins <c>-c</c>, <c>--count-matches</c>, <c>-l</c>, <c>--files-without-match</c>, <c>--include-zero</c> and <c>-q</c> against ripgrep 16.0.0.</summary>
[TestClass]
public sealed class SummaryOutputTests
{
    [TestMethod]
    public void Print_Count_PrintsMatchingLinesPerFileWithAMatch() =>
        Assert.AreEqual("a.txt:3\n", Print(new StandardPrinterOptions { Mode = OutputMode.Count, WithFilename = true }, AlphaInA(), NothingInB()));

    [TestMethod]
    public void Print_CountWithoutFilename_PrintsOnlyTheCount() =>
        Assert.AreEqual("3\n1\n", Print(new StandardPrinterOptions { Mode = OutputMode.Count }, AlphaInA(), AlphaInC()));

    [TestMethod]
    public void Print_CountIncludeZero_PrintsFilesWithoutAMatch() =>
        Assert.AreEqual(
            "b.txt:0\na.txt:3\n",
            Print(new StandardPrinterOptions { Mode = OutputMode.Count, WithFilename = true, IncludeZero = true }, NothingInB(), AlphaInA()));

    [TestMethod]
    public void Print_CountMatches_PrintsMatchesPerFile()
    {
        Assert.AreEqual("a.txt:4\nsub/c.txt:1\n", Print(new StandardPrinterOptions { Mode = OutputMode.CountMatches, WithFilename = true }, AlphaInA(), AlphaInC()));
        Assert.AreEqual(
            "b.txt:0\na.txt:4\n",
            Print(new StandardPrinterOptions { Mode = OutputMode.CountMatches, WithFilename = true, IncludeZero = true }, NothingInB(), AlphaInA()));
    }

    [TestMethod]
    public void Print_CountNull_EndsThePathWithNul() =>
        Assert.AreEqual("a.txt\03\nsub/c.txt\01\n", Print(new StandardPrinterOptions { Mode = OutputMode.Count, WithFilename = true, Null = true }, AlphaInA(), AlphaInC()));

    [TestMethod]
    public void Print_CountWithPathSeparator_ReplacesSlashes() =>
        Assert.AreEqual("sub:c.txt:1\n", Print(new StandardPrinterOptions { Mode = OutputMode.Count, WithFilename = true, PathSeparator = (byte)':' }, AlphaInC()));

    [TestMethod]
    public void Print_FilesWithMatches_PrintsEachMatchingPath()
    {
        Assert.AreEqual("a.txt\n", Print(new StandardPrinterOptions { Mode = OutputMode.FilesWithMatches, IncludeZero = true }, AlphaInA(), NothingInB()));
        Assert.AreEqual("sub/c.txt\0a.txt\0", Print(new StandardPrinterOptions { Mode = OutputMode.FilesWithMatches, Null = true }, AlphaInC(), AlphaInA()));
    }

    [TestMethod]
    public void Print_FilesWithoutMatch_PrintsEachPathWithoutAMatch()
    {
        Assert.AreEqual("b.txt\n", Print(new StandardPrinterOptions { Mode = OutputMode.FilesWithoutMatch, IncludeZero = true }, AlphaInA(), NothingInB()));
        Assert.AreEqual("b.txt\0", Print(new StandardPrinterOptions { Mode = OutputMode.FilesWithoutMatch, Null = true }, AlphaInA(), NothingInB()));
    }

    [TestMethod]
    public void Print_Quiet_PrintsNothing() =>
        Assert.AreEqual(string.Empty, Print(new StandardPrinterOptions { Mode = OutputMode.Quiet, WithFilename = true }, AlphaInA()));
}
