namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexCapturesTests
{
    [TestMethod]
    public void CopyTo_None_WritesNoPosition()
    {
        int[] slots = [7, 7, 7, 7];

        GoRegexCaptures.None.CopyTo(slots);

        CollectionAssert.AreEqual(new[] { -1, -1, -1, -1 }, slots);
    }

    [TestMethod]
    public void With_SlotNotedBefore_TakesItsPlaceOnlyInTheNewCaptures()
    {
        GoRegexCaptures first = GoRegexCaptures.None.With(2, 5, 4);
        GoRegexCaptures second = first.With(2, 6, 4).With(3, 8, 4);
        int[] ofFirst = new int[4];
        int[] ofSecond = new int[4];

        first.CopyTo(ofFirst);
        second.CopyTo(ofSecond);

        CollectionAssert.AreEqual(new[] { -1, -1, 5, -1 }, ofFirst);
        CollectionAssert.AreEqual(new[] { -1, -1, 6, 8 }, ofSecond);
    }

    [TestMethod]
    public void With_ManyNotes_HoldsNoMoreThanTheLongestChainAndTheLastOfEachSlot()
    {
        const int SlotCount = 40;
        GoRegexCaptures captures = GoRegexCaptures.None;
        int longest = 0;
        for (int position = 0; position < 10_000; position++)
        {
            captures = captures.With(position % (SlotCount - 1), position, SlotCount);
            longest = Math.Max(longest, captures.ChainLength);
        }

        int[] slots = new int[SlotCount];
        captures.CopyTo(slots);

        Assert.AreEqual(GoRegexCaptures.LongestChain(SlotCount), longest);
        CollectionAssert.AreEqual(Enumerable.Range(0, SlotCount).Select(slot => slot == SlotCount - 1 ? -1 : Last(slot, SlotCount - 1)).ToArray(), slots);
    }

    private static int Last(int slot, int period) => slot + ((9_999 - slot) / period * period);
}
