using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins HighlightedLineRanges to bat 0.27.0's -H parsing and checking.</summary>
[TestClass]
public sealed class HighlightedLineRangesTests
{
    [TestMethod]
    public void TryParse_NoValues_HighlightsNothing()
    {
        bool parses = HighlightedLineRanges.TryParse([], out HighlightedLineRanges highlighted, out string? error);

        Assert.IsTrue(parses);
        Assert.IsNull(error);
        Assert.AreSame(HighlightedLineRanges.None, highlighted);
        Assert.IsFalse(highlighted.IsHighlighted(1, new MaxBufferedLineNumber(1, true)));
    }

    [TestMethod]
    public void TryParse_BadValue_GivesBatsMessage()
    {
        bool parses = HighlightedLineRanges.TryParse(["y"], out HighlightedLineRanges highlighted, out string? error);

        Assert.IsFalse(parses);
        Assert.AreEqual("invalid digit found in string", error);
        Assert.AreSame(HighlightedLineRanges.None, highlighted);
    }

    [TestMethod]
    [DataRow(1UL, false)]
    [DataRow(2UL, true)]
    [DataRow(4UL, true)]
    [DataRow(5UL, false)]
    [DataRow(9UL, true)]
    public void IsHighlighted_Line_IsInsideAHighlightedRange(ulong line, bool expected)
    {
        Assert.IsTrue(HighlightedLineRanges.TryParse(["2:4", "-1:"], out HighlightedLineRanges highlighted, out _));

        bool isHighlighted = highlighted.IsHighlighted(line, new MaxBufferedLineNumber(10, true));

        Assert.AreEqual(expected, isHighlighted);
    }
}
