namespace Snip.Gdu.Scanner.Filters.GoRegex;

[TestClass]
public sealed class GoRegexNamedClassesTests
{
    [TestMethod]
    [DataRow('d', false)]
    [DataRow('W', true)]
    public void TryPerl_ClassLetter_FindsIt(char letter, bool expectedNegated)
    {
        Assert.IsTrue(GoRegexNamedClasses.TryPerl(letter, out GoRegexRuneSet set, out bool negated));
        Assert.AreEqual(expectedNegated, negated);
        Assert.IsTrue(set.Contains('5'));
    }

    [TestMethod]
    public void TryPerl_OtherLetter_FindsNothing()
    {
        Assert.IsFalse(GoRegexNamedClasses.TryPerl('q', out _, out _));
    }

    [TestMethod]
    [DataRow("[:xdigit:]", false, 'f')]
    [DataRow("[:^space:]", true, ' ')]
    [DataRow("[:punct:]", false, '~')]
    public void TryPosix_KnownName_FindsIt(string bracketed, bool expectedNegated, char member)
    {
        Assert.IsTrue(GoRegexNamedClasses.TryPosix(bracketed, out GoRegexRuneSet set, out bool negated));
        Assert.AreEqual(expectedNegated, negated);
        Assert.IsTrue(set.Contains(member));
    }

    [TestMethod]
    public void TryPosix_UnknownName_FindsNothing()
    {
        Assert.IsFalse(GoRegexNamedClasses.TryPosix("[:^^alpha:]", out _, out _));
    }
}
