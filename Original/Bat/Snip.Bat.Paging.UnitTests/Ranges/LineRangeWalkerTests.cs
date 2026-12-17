using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins LineRangeWalker to the lines bat 0.27.0 printed with -r, measured with the pinned binary.</summary>
[TestClass]
public sealed class LineRangeWalkerTests
{
    private const string TenLines = "1\n2\n3\n4\n5\n6\n7\n8\n9\n10\n";
    private const string SqueezeFixture = "a\n\n\n\nb\tc\n";

    [TestMethod]
    [DataRow("3", "3\n")]
    [DataRow("3:5", "3\n4\n5\n")]
    [DataRow("3:", "3\n4\n5\n6\n7\n8\n9\n10\n")]
    [DataRow(":3", "1\n2\n3\n")]
    [DataRow("3:+2", "3\n4\n5\n")]
    [DataRow("5:-2", "3\n4\n5\n")]
    [DataRow("-3:", "8\n9\n10\n")]
    [DataRow(":-3", "1\n2\n3\n4\n5\n6\n7\n")]
    [DataRow("5::1", "4\n5\n6\n")]
    [DataRow("4:5:1", "3\n4\n5\n6\n")]
    [DataRow("5:3", "")]
    [DataRow("0", "")]
    [DataRow("0:2", "1\n2\n")]
    [DataRow("+3", "3\n")]
    [DataRow("3:+18446744073709551615", "3\n4\n5\n6\n7\n8\n9\n10\n")]
    [DataRow("-12:", TenLines)]
    public void Walk_OneRange_PrintsTheLinesBatPrinted(string range, string expected)
    {
        string printed = PlainPrinting.Print(TenLines, [range]);

        Assert.AreEqual(expected, printed);
    }

    [TestMethod]
    public void Walk_SeveralRanges_PrintsTheirUnionAsBatPlainOutputTable()
    {
        Assert.AreEqual("a\nb\tc\n", PlainPrinting.Print(SqueezeFixture, ["1:1", "5"]));
        Assert.AreEqual("b\n", PlainPrinting.Print("a\nb\n", ["2:"]));
        Assert.AreEqual("1\n9\n10\n", PlainPrinting.Print(TenLines, ["-2:", "1"]));
    }

    [TestMethod]
    public void Walk_NoRanges_PrintsEveryLine()
    {
        Assert.AreEqual(SqueezeFixture, PlainPrinting.Print(SqueezeFixture, []));
        Assert.AreEqual("a\nb", PlainPrinting.Print("a\nb", []));
    }

    [TestMethod]
    public void Walk_FromEndRangeEndsBeforeALaterRange_StopsThereAsBatDoes()
    {
        string printed = PlainPrinting.Print(TenLines, [":-8", "9"]);

        Assert.AreEqual("1\n2\n", printed);
    }

    [TestMethod]
    public void Walk_Snip_MarksEachRangeAfterTheFirst()
    {
        Assert.IsTrue(LineRanges.TryParse(["1", "3:4", "6"], out LineRanges ranges, out _));

        ulong[] snipped =
        [
            .. LineRangeWalker.Walk(PlainPrinting.SplitLines(TenLines), ranges, snip: true)
                .Where(walked => walked.StartsNewRange)
                .Select(walked => walked.Number),
        ];

        CollectionAssert.AreEqual(new ulong[] { 3, 6 }, snipped);
    }

    [TestMethod]
    public void Walk_WithoutSnip_MarksNoRange()
    {
        Assert.IsTrue(LineRanges.TryParse(["1", "3"], out LineRanges ranges, out _));

        bool anySnip = LineRangeWalker.Walk(PlainPrinting.SplitLines(TenLines), ranges, snip: false)
            .Any(walked => walked.StartsNewRange);

        Assert.IsFalse(anySnip);
    }

    [TestMethod]
    public void Walk_NumberNonblank_BlankLinesTakeTheNextNumberWithoutAdvancingIt()
    {
        Assert.IsTrue(LineRanges.TryParse(["2"], out LineRanges ranges, out _));

        WalkedLine<string>[] shown =
        [
            .. LineRangeWalker.Walk(PlainPrinting.SplitLines(SqueezeFixture), ranges, snip: false, line => line == "\n")
                .Where(walked => !walked.IsOutOfRange),
        ];

        CollectionAssert.AreEqual(new[] { "\n", "\n", "\n", "b\tc\n" }, shown.Select(walked => walked.Line).ToArray());
        Assert.IsTrue(shown.All(walked => walked.Number == 2));
    }

    [TestMethod]
    public void Walk_ReadAhead_ReportsTentativeThenFinalHighestLine()
    {
        Assert.IsTrue(LineRanges.TryParse(["-1:"], out LineRanges ranges, out _));

        MaxBufferedLineNumber[] seen =
        [
            .. LineRangeWalker.Walk(PlainPrinting.SplitLines("a\nb\nc\n"), ranges, snip: false)
                .Select(walked => walked.MaxBuffered),
        ];

        CollectionAssert.AreEqual(
            new[] { new MaxBufferedLineNumber(2, false), new MaxBufferedLineNumber(3, false), new MaxBufferedLineNumber(3, true) },
            seen);
    }

    [TestMethod]
    public void Walk_LargestOffsetWrapsTheBufferSize_StillWalksEveryLine()
    {
        LineRanges ranges = LineRanges.Create([new LineRange(LineRangeBound.FromEnd(ulong.MaxValue), LineRangeBound.Absolute(ulong.MaxValue))]);

        int walked = LineRangeWalker.Walk(PlainPrinting.SplitLines(TenLines), ranges, snip: false).Count();

        Assert.AreEqual(10, walked);
    }

    [TestMethod]
    public void Walk_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LineRangeWalker.Walk<string>(null!, LineRanges.All, snip: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => LineRangeWalker.Walk(Array.Empty<string>(), null!, snip: false));
    }
}
