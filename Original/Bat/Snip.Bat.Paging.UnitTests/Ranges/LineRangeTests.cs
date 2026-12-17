using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>Pins LineRange's parsing and is_inside to bat 0.27.0, measured with the pinned binary.</summary>
[TestClass]
public sealed class LineRangeTests
{
    private const ulong Max = ulong.MaxValue;

    [TestMethod]
    [DataRow("40", 40UL, false, 40UL, false)]
    [DataRow("40:50", 40UL, false, 50UL, false)]
    [DataRow("40:", 40UL, false, Max, false)]
    [DataRow(":50", 0UL, false, 50UL, false)]
    [DataRow("-5:", 5UL, true, Max, false)]
    [DataRow(":-5", 0UL, false, 5UL, true)]
    [DataRow("40:+10", 40UL, false, 50UL, false)]
    [DataRow("40:-10", 30UL, false, 40UL, false)]
    [DataRow("5:-10", 0UL, false, 5UL, false)]
    [DataRow("3:++1", 3UL, false, 4UL, false)]
    [DataRow("18446744073709551615:+1", Max, false, Max, false)]
    [DataRow("5::1", 4UL, false, 6UL, false)]
    [DataRow("1::5", 0UL, false, 6UL, false)]
    [DataRow("4:5:1", 3UL, false, 6UL, false)]
    [DataRow("18446744073709551615:18446744073709551615:1", 18446744073709551614UL, false, Max, false)]
    [DataRow("+3", 3UL, false, 3UL, false)]
    public void TryParse_FormBatAccepts_GivesItsBounds(
        string text, ulong lower, bool lowerFromEnd, ulong upper, bool upperFromEnd)
    {
        bool parses = LineRange.TryParse(text, out LineRange range, out string? error);

        Assert.IsTrue(parses);
        Assert.IsNull(error);
        Assert.AreEqual(new LineRange(new LineRangeBound(lower, lowerFromEnd), new LineRangeBound(upper, upperFromEnd)), range);
    }

    [TestMethod]
    [DataRow("", "Empty line range")]
    [DataRow("x", "invalid digit found in string")]
    [DataRow("3:x", "invalid digit found in string")]
    [DataRow("x:3", "invalid digit found in string")]
    [DataRow("x:+z", "invalid digit found in string")]
    [DataRow(":", "cannot parse integer from empty string")]
    [DataRow("3:+", "Invalid character after +")]
    [DataRow("3:+z", "Invalid character after +")]
    [DataRow("40:+-10", "Invalid character after +")]
    [DataRow("3:-+1", "Invalid character after -")]
    [DataRow("3:-x", "Invalid character after -")]
    [DataRow("3:-", "Invalid character after -")]
    [DataRow("1:2:3:4", "Line range contained too many ':' characters. Expected format: 'N', 'N:M', 'N::C', or 'N:M:C'")]
    [DataRow(":-x", "invalid digit found in string")]
    [DataRow("-x:", "invalid digit found in string")]
    [DataRow(":x", "invalid digit found in string")]
    [DataRow("x:", "invalid digit found in string")]
    [DataRow("3::", "invalid digit found in string")]
    [DataRow("::", "invalid digit found in string")]
    [DataRow(":40:", "invalid digit found in string")]
    [DataRow("-2:5", "invalid digit found in string")]
    [DataRow(" 3", "invalid digit found in string")]
    [DataRow("-:", "cannot parse integer from empty string")]
    [DataRow(":-", "cannot parse integer from empty string")]
    [DataRow("--3:", "invalid digit found in string")]
    [DataRow("18446744073709551616", "number too large to fit in target type")]
    [DataRow("a::1", "Invalid line number in N::C format")]
    [DataRow("3::x", "Invalid context number in N::C format")]
    [DataRow("a:2:1", "Invalid start line number in N:M:C format")]
    [DataRow("1:b:1", "Invalid end line number in N:M:C format")]
    [DataRow("1:2:c", "Invalid context number in N:M:C format")]
    public void TryParse_MalformedRange_GivesBatsMessage(string text, string expected)
    {
        bool parses = LineRange.TryParse(text, out LineRange range, out string? error);

        Assert.IsFalse(parses);
        Assert.AreEqual(expected, error);
        Assert.AreEqual(LineRange.All, range);
    }

    [TestMethod]
    public void TryParse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LineRange.TryParse(null!, out _, out _));
    }

    [TestMethod]
    [DataRow(0UL, false, 3UL, true, 5UL, false, true)]
    [DataRow(4UL, false, 3UL, true, 3UL, false, false)]
    [DataRow(3UL, true, Max, false, 9UL, false, false)]
    [DataRow(3UL, true, 1UL, true, 9UL, false, false)]
    [DataRow(2UL, false, 4UL, false, 3UL, false, true)]
    [DataRow(2UL, false, 4UL, false, 5UL, true, false)]
    [DataRow(0UL, false, 3UL, true, 7UL, true, true)]
    [DataRow(0UL, false, 3UL, true, 8UL, true, false)]
    [DataRow(3UL, true, Max, false, 7UL, true, true)]
    [DataRow(3UL, true, Max, false, 6UL, true, false)]
    [DataRow(3UL, true, 1UL, true, 9UL, true, true)]
    [DataRow(3UL, true, 1UL, true, 10UL, true, false)]
    [DataRow(20UL, true, 0UL, false, 0UL, true, true)]
    public void IsInside_LineAgainstReadAhead_MatchesBat(
        ulong lower, bool lowerFromEnd, ulong upper, bool upperFromEnd, ulong line, bool isFinal, bool expected)
    {
        LineRange range = new(new LineRangeBound(lower, lowerFromEnd), new LineRangeBound(upper, upperFromEnd));

        bool inside = range.IsInside(line, new MaxBufferedLineNumber(10, isFinal));

        Assert.AreEqual(expected, inside);
    }

    [TestMethod]
    public void Absolute_And_FromEnd_SayWhichKindOfBound()
    {
        Assert.AreEqual(new LineRangeBound(4, false), LineRangeBound.Absolute(4));
        Assert.AreEqual(new LineRangeBound(4, true), LineRangeBound.FromEnd(4));
    }
}
