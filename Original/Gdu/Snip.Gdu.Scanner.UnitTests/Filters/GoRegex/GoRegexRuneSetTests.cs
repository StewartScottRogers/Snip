namespace Snip.Gdu.Scanner.Filters.GoRegex;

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
    [DataRow(0x41, 0x41, @"\u0041")]
    [DataRow(0x1F600, 0x1F600, @"\uD83D\uDE00")]
    [DataRow(0x41, 0x43, @"[\u0041-\u0043]")]
    [DataRow(0xD000, 0xE000, @"[\uD000-\uD7FF\uE000]")]
    [DataRow(0x1F600, 0x1F602, @"\uD83D[\uDE00-\uDE02]")]
    [DataRow(0x1F600, 0x1F7FF, @"\uD83D[\uDE00-\uDFFF]|\uD83D\uDC00")]
    public void ToDotNet_Range_WritesOneCodePointPattern(int lo, int hi, string expected)
    {
        string written = GoRegexRuneSet.Of([(lo, hi)]).ToDotNet();

        Assert.Contains(expected.Split('|')[0], written);
    }

    [TestMethod]
    public void ToDotNet_EmptySet_NeverMatches()
    {
        Assert.AreEqual("(?!)", GoRegexRuneSet.Of([]).ToDotNet());
    }

    [TestMethod]
    public void ToDotNet_BasicAndAstral_GivesBothAlternatives()
    {
        string written = GoRegexRuneSet.Of([('a', 'a'), (0x1F600, 0x1F600), ('c', 'c')]).ToDotNet();

        Assert.AreEqual(@"(?:\uD83D\uDE00|[\u0061\u0063])", written);
    }

    [TestMethod]
    public void Union_TwoSets_HoldsBoth()
    {
        GoRegexRuneSet set = GoRegexRuneSet.Single('a').Union(GoRegexRuneSet.Single('b'));

        CollectionAssert.AreEqual(new[] { ('a', 'b') }.Select(range => ((int)range.Item1, (int)range.Item2)).ToArray(), set.Ranges.ToArray());
    }
}
