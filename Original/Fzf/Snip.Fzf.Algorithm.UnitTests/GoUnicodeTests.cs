namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class GoUnicodeTests
{
    [TestMethod]
    [DataRow(0x20, true)]
    [DataRow(0x0B, true)]
    [DataRow(0x85, true)]
    [DataRow(0xA0, true)]
    [DataRow(0x3000, true)]
    [DataRow(0x41, false)]
    [DataRow(0x4E2D, false)]
    public void IsSpace_Rune_MatchesGo(int rune, bool expected)
    {
        Assert.AreEqual(expected, GoUnicode.IsSpace(rune));
    }

    [TestMethod]
    public void ToLower_UpperRune_ReturnsLower()
    {
        Assert.AreEqual('ł', GoUnicode.ToLower('Ł'));
    }

    [TestMethod]
    public void ToRunes_SurrogatePair_IsOneRune()
    {
        CollectionAssert.AreEqual(new[] { 'a', 0x1F600 }, GoUnicode.ToRunes("a\U0001F600"));
    }
}
