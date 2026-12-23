namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexClassParserTests
{
    [TestMethod]
    public void ParseBracket_NegatedClass_GivesTheComplementAndEndsAfterIt()
    {
        int position = 1;

        GoRegexRuneSet set = GoRegexClassParser.ParseBracket("x[^a-c]y", ref position, fold: false, GoRegexVersion.Go127);

        Assert.AreEqual(7, position);
        Assert.IsFalse(set.Contains('b'));
        Assert.IsTrue(set.Contains('d'));
    }

    [TestMethod]
    public void ParseBracket_FoldedRange_HoldsBothCases()
    {
        int position = 0;

        GoRegexRuneSet set = GoRegexClassParser.ParseBracket("[a-c]", ref position, fold: true, GoRegexVersion.Go127);

        Assert.IsTrue(set.Contains('B'));
    }

    [TestMethod]
    public void TryUnicodeClass_NotABackslashP_IsFalse()
    {
        int position = 0;

        Assert.IsFalse(GoRegexClassParser.TryUnicodeClass(@"\d", ref position, fold: false, GoRegexVersion.Go127, out _));
        Assert.IsFalse(GoRegexClassParser.TryUnicodeClass("p", ref position, fold: false, GoRegexVersion.Go127, out _));
        Assert.IsFalse(GoRegexClassParser.TryUnicodeClass("ab", ref position, fold: false, GoRegexVersion.Go127, out _));
    }

    [TestMethod]
    public void TryPerlClass_NotAPerlClass_IsFalse()
    {
        int position = 0;

        Assert.IsFalse(GoRegexClassParser.TryPerlClass(@"\q", ref position, fold: false, out _));
        Assert.IsFalse(GoRegexClassParser.TryPerlClass("d", ref position, fold: false, out _));
        Assert.IsFalse(GoRegexClassParser.TryPerlClass("ad", ref position, fold: false, out _));
    }

    [TestMethod]
    public void TryPerlClass_FoldedNegatedDigit_LeavesDigitsOut()
    {
        int position = 0;

        Assert.IsTrue(GoRegexClassParser.TryPerlClass(@"\D", ref position, fold: true, out GoRegexRuneSet set));
        Assert.IsFalse(set.Contains('3'));
        Assert.AreEqual(2, position);
    }
}
