using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins LineRanges' parsing and check to bat 0.27.0's LineRanges.</summary>
[TestClass]
public sealed class LineRangesTests
{
    [TestMethod]
    public void TryParse_NoValues_SelectsEveryLine()
    {
        bool parses = LineRanges.TryParse([], out LineRanges ranges, out string? error);

        Assert.IsTrue(parses);
        Assert.IsNull(error);
        Assert.AreSame(LineRanges.All, ranges);
    }

    [TestMethod]
    public void TryParse_ABadValueAmongGoodOnes_GivesTheFirstBadValuesMessage()
    {
        bool parses = LineRanges.TryParse(["1", "x", ""], out LineRanges ranges, out string? error);

        Assert.IsFalse(parses);
        Assert.AreEqual("invalid digit found in string", error);
        Assert.AreSame(LineRanges.All, ranges);
    }

    [TestMethod]
    public void TryParse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LineRanges.TryParse(null!, out _, out _));
    }

    [TestMethod]
    public void Create_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LineRanges.Create(null!));
    }

    [TestMethod]
    public void LargestOffsetFromEnd_BoundsCountedFromTheEnd_IsTheLargest()
    {
        Assert.IsTrue(LineRanges.TryParse(["-3:", ":-7", "2:4"], out LineRanges ranges, out _));

        Assert.AreEqual(7UL, ranges.LargestOffsetFromEnd);
        Assert.AreEqual(0UL, LineRanges.All.LargestOffsetFromEnd);
    }

    [TestMethod]
    [DataRow(3UL, 10UL, false, RangeCheckResult.InRange)]
    [DataRow(1UL, 10UL, false, RangeCheckResult.BeforeOrBetweenRanges)]
    [DataRow(5UL, 10UL, false, RangeCheckResult.BeforeOrBetweenRanges)]
    [DataRow(9UL, 10UL, false, RangeCheckResult.AfterLastRange)]
    [DataRow(8UL, 10UL, true, RangeCheckResult.AfterLastRange)]
    public void Check_LineAgainstRanges_MatchesBat(ulong line, ulong maxBuffered, bool isFinal, RangeCheckResult expected)
    {
        Assert.IsTrue(LineRanges.TryParse(["3:4", "6:8"], out LineRanges absolute, out _));
        LineRanges withFromEnd = LineRanges.Create([new LineRange(LineRangeBound.Absolute(3), LineRangeBound.Absolute(4)), new LineRange(LineRangeBound.Absolute(1), LineRangeBound.FromEnd(3))]);
        LineRanges ranges = isFinal ? withFromEnd : absolute;

        RangeCheckResult result = ranges.Check(line, new MaxBufferedLineNumber(maxBuffered, isFinal));

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Check_NoRanges_IsBeforeUntilTheLastLineNumber()
    {
        Assert.AreEqual(RangeCheckResult.BeforeOrBetweenRanges, LineRanges.None.Check(5, new MaxBufferedLineNumber(5, true)));
        Assert.AreEqual(RangeCheckResult.AfterLastRange, LineRanges.None.Check(ulong.MaxValue, new MaxBufferedLineNumber(5, false)));
    }
}
