namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexUnicodeClassesTests
{
    [TestMethod]
    [DataRow("Old_Italic", "Olditalic")]
    [DataRow("lu", "Lu")]
    [DataRow("UPPERCASE letter", "Uppercaseletter")]
    [DataRow("", "")]
    public void Canonical_Name_IsGosCanonicalName(string name, string expected)
    {
        Assert.AreEqual(expected, GoRegexUnicodeClasses.Canonical(name));
    }

    [TestMethod]
    [DataRow("Lu", 'A', true)]
    [DataRow("LU", 'a', false)]
    [DataRow("Letter", 'a', true)]
    [DataRow("digit", '7', true)]
    [DataRow("ascii", 'z', true)]
    [DataRow("Zs", ' ', true)]
    public void TryFind_Category_GivesItsCodePoints(string name, char member, bool expected)
    {
        Assert.IsTrue(GoRegexUnicodeClasses.TryFind(name, GoRegexVersion.Go127, out GoRegexRuneSet set));
        Assert.AreEqual(expected, set.Contains(member));
    }

    [TestMethod]
    [DataRow("Greek", true)]
    [DataRow("sign-writing", true)]
    [DataRow("Foo", false)]
    [DataRow("", false)]
    public void TryFind_OtherName_KnowsOnlyScripts(string name, bool expected)
    {
        Assert.AreEqual(expected, GoRegexUnicodeClasses.TryFind(name, GoRegexVersion.Go127, out _));
    }
}
