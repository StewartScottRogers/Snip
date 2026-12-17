using Snip.Ripgrep.Printer.Standard;
using static Snip.Ripgrep.Printer.UnitTests.Standard.PrinterFixture;

namespace Snip.Ripgrep.Printer.UnitTests.Standard;

/// <summary>Pins <c>--stats</c> against ripgrep 16.0.0, with the timings from an injected clock.</summary>
[TestClass]
public sealed class StatisticsOutputTests
{
    private static readonly SteppingTimeProvider Clock = new(TimeSpan.FromTicks(47050));

    [TestMethod]
    public void Finish_Stats_PrintsTheBlockAfterTheLines() =>
        Assert.AreEqual(
            "a.txt:alpha beta alpha\na.txt:delta alpha\na.txt:alpha\n\n4 matches\n3 matched lines\n1 files contained matches\n2 files searched\n"
            + "53 bytes printed\n68 bytes searched\n0.000031 seconds spent searching\n0.004705 seconds total\n",
            Print(
                new StandardPrinterOptions { WithFilename = true, Stats = true },
                new SteppingTimeProvider(TimeSpan.FromTicks(47050)),
                AlphaInA(TimeSpan.FromTicks(200)),
                NothingInB(TimeSpan.FromTicks(110))));

    [TestMethod]
    public void Finish_StatsInASummaryMode_PrintsNoBytes() =>
        Assert.AreEqual(
            "a.txt:3\n\n4 matches\n3 matched lines\n1 files contained matches\n2 files searched\n"
            + "0 bytes printed\n68 bytes searched\n0.000019 seconds spent searching\n0.004609 seconds total\n",
            Print(
                new StandardPrinterOptions { Mode = OutputMode.Count, WithFilename = true, Stats = true },
                new SteppingTimeProvider(TimeSpan.FromTicks(46090)),
                AlphaInA(TimeSpan.FromTicks(190)),
                NothingInB()));

    [TestMethod]
    public void Finish_StatsWithoutAMatch_CountsTheFileSearched() =>
        Assert.AreEqual(
            "\n0 matches\n0 matched lines\n0 files contained matches\n1 files searched\n"
            + "0 bytes printed\n60 bytes searched\n0.000013 seconds spent searching\n0.001780 seconds total\n",
            Print(
                new StandardPrinterOptions { Mode = OutputMode.Count, Stats = true },
                new SteppingTimeProvider(TimeSpan.FromTicks(17800)),
                File("a.txt", 60, TimeSpan.FromTicks(130))));

    [TestMethod]
    public void Finish_StatsUnderHeading_CountsTheHeadingBytes() =>
        StringAssert.Contains(
            Print(
                new StandardPrinterOptions { WithFilename = true, Heading = true, Stats = true },
                Clock,
                File("e.txt", 19, default, Line(1, 0, "alpha\n", (0, 5))),
                AlphaInC()),
            "e.txt\nalpha\n\nsub/c.txt\nalpha\n\n2 matches\n2 matched lines\n2 files contained matches\n2 files searched\n29 bytes printed\n25 bytes searched\n");

    [TestMethod]
    public void Finish_WithoutStats_PrintsNothingMore() =>
        Assert.AreEqual("alpha\n", Print(new StandardPrinterOptions(), AlphaInC()));

    [TestMethod]
    public void Statistics_GathersTheTotals()
    {
        using MemoryStream stream = new();
        StandardPrinter printer = new(stream, new StandardPrinterOptions { Mode = OutputMode.Quiet }, TimeProvider.System);
        printer.Print(AlphaInA(TimeSpan.FromSeconds(1)));
        printer.Print(NothingInB(TimeSpan.FromSeconds(2)));
        SearchStatistics statistics = printer.Statistics;
        Assert.AreEqual(4, statistics.Matches);
        Assert.AreEqual(3, statistics.MatchedLines);
        Assert.AreEqual(1, statistics.FilesWithMatches);
        Assert.AreEqual(2, statistics.FilesSearched);
        Assert.AreEqual(68, statistics.BytesSearched);
        Assert.AreEqual(TimeSpan.FromSeconds(3), statistics.SearchElapsed);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        using MemoryStream stream = new();
        Assert.ThrowsExactly<ArgumentNullException>(() => new StandardPrinter(null!, new StandardPrinterOptions(), TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StandardPrinter(stream, null!, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StandardPrinter(stream, new StandardPrinterOptions(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new StandardPrinter(stream, new StandardPrinterOptions(), TimeProvider.System).Print(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SearchStatistics().Add(null!));
    }
}
