namespace Snip.Gdu.Scanner.Filters.GoRegex;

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
    public void Lookup_Category_GivesItsCodePoints(string name, char member, bool expected)
    {
        Assert.AreEqual(GoRegexUnicodeClasses.Kind.Category, GoRegexUnicodeClasses.Lookup(name, out GoRegexRuneSet set));
        Assert.AreEqual(expected, set.Contains(member));
    }

    [TestMethod]
    [DataRow("Greek", "Script")]
    [DataRow("sign-writing", "Script")]
    [DataRow("Foo", "Unknown")]
    [DataRow("", "Unknown")]
    public void Lookup_OtherName_SaysWhatItIs(string name, string expected)
    {
        Assert.AreEqual(expected, GoRegexUnicodeClasses.Lookup(name, out _).ToString());
    }
}
