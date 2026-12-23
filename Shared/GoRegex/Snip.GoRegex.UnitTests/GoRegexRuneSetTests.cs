namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexRuneSetTests
{
    [TestMethod]
    public void Of_OverlappingAndAdjacentRanges_MergesThem()
    {
        GoRegexRuneSet set = GoRegexRuneSet.Of([(10, 20), (1, 5), (6, 8), (15, 30)]);

        CollectionAssert.AreEqual(new[] { (1, 8), (10, 30) }, set.Ranges.ToArray());
    }

    [TestMethod]
    public void Negate_RangesTouchingBothEnds_GivesTheGapsOnly()
    {
        GoRegexRuneSet set = GoRegexRuneSet.Of([(0, 9), (20, GoRegexRuneSet.MaxRune)]).Negate();

        CollectionAssert.AreEqual(new[] { (10, 19) }, set.Ranges.ToArray());
    }

    [TestMethod]
    public void Fold_Letter_AddsItsWholeOrbit()
    {
        GoRegexRuneSet set = GoRegexRuneSet.Single('k').Fold();

        Assert.IsTrue(set.Contains('K'));
        Assert.IsTrue(set.Contains(0x212A));
        Assert.IsFalse(set.Contains('j'));
    }

    [TestMethod]
    [DataRow('k', 0x212A)]
    [DataRow('1', '1')]
    public void FoldedSingle_CodePoint_HoldsItsOrbit(int rune, int member)
    {
        Assert.IsTrue(GoRegexRuneSet.FoldedSingle(rune).Contains(member));
    }

    [TestMethod]
    [DataRow(-1, false)]
    [DataRow(9, false)]
    [DataRow(10, true)]
    [DataRow(127, true)]
    [DataRow(128, true)]
    [DataRow(200, true)]
    [DataRow(201, false)]
    [DataRow(300, true)]
    [DataRow(301, false)]
    [DataRow(401, true)]
    [DataRow(GoRegexRuneSet.MaxRune, false)]
    public void Contains_CodePoint_TellsWhetherARangeHoldsIt(int rune, bool expected)
    {
        Assert.AreEqual(expected, GoRegexRuneSet.Of([(10, 200), (300, 300), (400, 500)]).Contains(rune));
    }

    [TestMethod]
    public void IsSingle_Sets_TellsOneCodePointFromOthers()
    {
        Assert.IsTrue(GoRegexRuneSet.Single('a').IsSingle);
        Assert.IsFalse(GoRegexRuneSet.Empty.IsSingle);
        Assert.IsFalse(GoRegexRuneSet.Of([(1, 2)]).IsSingle);
    }
}
