using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>Pins CPython 3.14.11's <c>fnmatch</c> on Windows (<c>Lib/fnmatch.py</c> lines 53-209), read from the source.</summary>
[TestClass]
public sealed class FileNamePatternTests
{
    [TestMethod]
    [DataRow("*", "")]
    [DataRow("*.csv", "a.csv")]
    [DataRow("*.CSV", "a.csv")]
    [DataRow("a*", "A")]
    [DataRow("a**b*c", "axbxbc")]
    [DataRow("*ab*", "aab")]
    [DataRow("?.csv", "é.csv")]
    [DataRow("?.csv", "😀.csv")]
    [DataRow("a.b*", "a.b")]
    [DataRow("[ab]", "B")]
    [DataRow("[a-c]", "b")]
    [DataRow("[a-c]", "c")]
    [DataRow("[!a-c]", "d")]
    [DataRow("[]]", "]")]
    [DataRow("[!]]", "a")]
    [DataRow("[]-a]", "^")]
    [DataRow("[-a]", "-")]
    [DataRow("[a-]", "-")]
    [DataRow("[!-a]", "b")]
    [DataRow("[a-cx-z]", "y")]
    [DataRow("[a-c-e]", "-")]
    [DataRow("[^a]", "^")]
    [DataRow("[😀-😂]", "😁")]
    [DataRow("[a", "[a")]
    [DataRow("[", "[")]
    [DataRow("[!", "[!")]
    [DataRow("[]", "[]")]
    [DataRow("[!]", "[!]")]
    [DataRow("[!b-a]", "x")]
    [DataRow("[c-ba-z]", "q")]
    public void IsMatch_NameThePatternDescribes_IsTrue(string pattern, string name)
    {
        Assert.IsTrue(new FileNamePattern(pattern).IsMatch(name));
    }

    [TestMethod]
    [DataRow("*.csv", "a.csv.gz")]
    [DataRow("?", "")]
    [DataRow("?", "ab")]
    [DataRow("a", "ab")]
    [DataRow("a*b", "a")]
    [DataRow("a.b", "axb")]
    [DataRow("[a-c]", "d")]
    [DataRow("[a-c]", "B-")]
    [DataRow("[!a-c]", "b")]
    [DataRow("[!-a]", "-")]
    [DataRow("[b-a]", "a")]
    [DataRow("[b-a]", "-")]
    [DataRow("[c-ba-z]", "-")]
    [DataRow("[^a]", "b")]
    public void IsMatch_AnyOtherName_IsFalse(string pattern, string name)
    {
        Assert.IsFalse(new FileNamePattern(pattern).IsMatch(name));
    }

    // [b-a!-z]: the empty range b-a goes (lines 157-160), leaving "!-z", which negates "-" and "z" (lines 175-176).
    [TestMethod]
    [DataRow("a", true)]
    [DataRow("-", false)]
    [DataRow("z", false)]
    public void IsMatch_EmptyRangeThenExclamationMark_NegatesTheRest(string name, bool expected)
    {
        Assert.AreEqual(expected, new FileNamePattern("[b-a!-z]").IsMatch(name));
    }

    // A Windows file name may hold half a surrogate pair, which is one character to Python.
    [TestMethod]
    public void IsMatch_LoneSurrogate_IsOneCharacter()
    {
        string loneSurrogate = ((char)0xD83D).ToString();

        Assert.IsTrue(new FileNamePattern("?").IsMatch(loneSurrogate));
        Assert.IsTrue(new FileNamePattern("?a").IsMatch(loneSurrogate + "a"));
    }
}
