namespace Snip.Eza.Sorting.UnitTests;

[TestClass]
public sealed class NaturalNameComparerTests
{
    [TestMethod]
    [DataRow("9", "10", -1)]
    [DataRow("10", "9", 1)]
    [DataRow("a001", "a01", -1)]
    [DataRow("a01", "a1", -1)]
    [DataRow("a1", "a01", 1)]
    [DataRow("a0", "a0b", -1)]
    [DataRow("a00", "a0", 1)]
    [DataRow("a0", "a00", -1)]
    [DataRow("a13", "a123", -1)]
    [DataRow("a129", "a131", -1)]
    [DataRow("a01X", "a01b", 1)]
    [DataRow("x09y1", "x9y9", -1)]
    [DataRow("a12", "a13", -1)]
    [DataRow("a13", "a12", 1)]
    [DataRow("a123", "a13", 1)]
    [DataRow("a 2", "a2", 0)]
    [DataRow("a1b", "a1a", 1)]
    [DataRow("abc", "abc", 0)]
    [DataRow("ab", "abc", -1)]
    [DataRow("B", "a", 1)]
    [DataRow("_", "a", -1)]
    public void IgnoringCase_ComparesNaturally(string x, string y, int expected) =>
        Assert.AreEqual(expected, Math.Sign(NaturalNameComparer.IgnoringCase.Compare(x, y)));

    [TestMethod]
    [DataRow("B", "a", -1)]
    [DataRow("Zed", "_und", -1)]
    public void CaseSensitive_ComparesCodePoints(string x, string y, int expected) =>
        Assert.AreEqual(expected, Math.Sign(NaturalNameComparer.CaseSensitive.Compare(x, y)));

    [TestMethod]
    public void Compare_TreatsNullAsEmpty()
    {
        Assert.AreEqual(0, NaturalNameComparer.IgnoringCase.Compare(null, string.Empty));
        Assert.AreEqual(-1, Math.Sign(NaturalNameComparer.IgnoringCase.Compare("a", null) * -1));
    }
}
