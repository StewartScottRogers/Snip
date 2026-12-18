namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexCaseOrbitsTests
{
    [TestMethod]
    public void ByRune_LongS_FoldsWithS()
    {
        CollectionAssert.AreEquivalent(new[] { 'S', 's', 0x17F }.Select(rune => (int)rune).ToArray(), GoRegexCaseOrbits.ByRune[0x17F]);
    }

    [TestMethod]
    [DataRow(0x130)]
    [DataRow(0x131)]
    [DataRow('1')]
    public void ByRune_TurkishIOrUncased_HasNoOrbit(int rune)
    {
        Assert.IsFalse(GoRegexCaseOrbits.ByRune.ContainsKey(rune));
    }
}
