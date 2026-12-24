namespace Snip.RustRegex.Structure;

[TestClass]
public sealed class CharacterSetTests
{
    private static readonly CharacterSet Letters = CharacterSet.Of(('a', 'c'), ('x', 'z'));

    [TestMethod]
    public void Of_OverlappingAndTouchingRangesInAnyOrder_JoinsThem()
    {
        CharacterSet set = CharacterSet.Of((20, 25), (1, 3), (4, 6), (2, 2), (22, 30), (8, 9));

        Assert.AreEqual("[1-6 8-9 14-1E]", NodeText.Of(set));
        Assert.AreEqual(19, set.Count);
        Assert.IsFalse(set.IsEmpty);
    }

    [TestMethod]
    [DataRow('a', true)]
    [DataRow('b', true)]
    [DataRow('c', true)]
    [DataRow('d', false)]
    [DataRow('x', true)]
    [DataRow('z', true)]
    [DataRow('{', false)]
    [DataRow('A', false)]
    [DataRow('`', false)]
    public void Contains_Character_TellsWhetherARangeHoldsIt(char character, bool expected) => Assert.AreEqual(expected, Letters.Contains(character));

    [TestMethod]
    public void Contains_FirstRangeStartsAtZero_HoldsZero() => Assert.IsTrue(CharacterSet.Of((0, 5)).Contains(0));

    [TestMethod]
    public void Complement_RangesInside_GivesTheGaps() => Assert.AreEqual("[0-60 64-77 7B-FF]", NodeText.Of(Letters.Complement(0xFF)));

    [TestMethod]
    public void Complement_RangesAtBothEnds_GivesWhatIsBetween() => Assert.AreEqual("[6-F9]", NodeText.Of(CharacterSet.Of((0, 5), (0xFA, 0xFF)).Complement(0xFF)));

    [TestMethod]
    public void Complement_Everything_IsEmpty() => Assert.IsTrue(CharacterSet.Of((0, 0xFF)).Complement(0xFF).IsEmpty);

    [TestMethod]
    public void Without_CharactersItHolds_LeavesThemOut() => Assert.AreEqual("[61 63 78-79]", NodeText.Of(Letters.Without("bz")));

    [TestMethod]
    public void Without_CharactersItDoesNotHold_IsTheSameSet() => Assert.AreSame(Letters, Letters.Without("\r\n"));

    [TestMethod]
    public void Equals_SameRanges_IsTrue()
    {
        CharacterSet other = CharacterSet.Of(('x', 'z'), ('a', 'b'), ('c', 'c'));

        Assert.IsTrue(Letters.Equals(Letters));
        Assert.IsTrue(Letters.Equals((object)other));
        Assert.AreEqual(Letters.GetHashCode(), other.GetHashCode());
    }

    [TestMethod]
    public void Equals_OtherRangesOrNoSet_IsFalse()
    {
        Assert.IsFalse(Letters.Equals(CharacterSet.Of(('a', 'c'))));
        Assert.IsFalse(Letters.Equals(null));
        Assert.IsFalse(Letters.Equals((object)"abc"));
    }
}
