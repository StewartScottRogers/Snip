using Snip.Csvkit.Agate.Table;
namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary><c>str.upper</c> and <c>str</c> ordering, pinned from Unicode's <c>SpecialCasing.txt</c> and CPython's code point comparison.</summary>
[TestClass]
public sealed class PythonStrSortingTests
{
    [TestMethod]
    [DataRow("abc", "ABC", DisplayName = "Simple mapping")]
    [DataRow("stra\u00DFe", "STRASSE", DisplayName = "Sharp s to SS")]
    [DataRow("\uFB01x", "FIX", DisplayName = "fi ligature")]
    [DataRow("\u0149", "\u02BCN", DisplayName = "n preceded by apostrophe")]
    [DataRow("\U00010428", "\U00010400", DisplayName = "A letter past U+FFFF")]
    [DataRow("1-\u00E9", "1-\u00C9", DisplayName = "Non-letters stay")]
    public void Upper_Text_UpperCasesAsPythonDoes(string text, string expected)
    {
        string upper = PythonStrSorting.Upper(text);

        Assert.AreEqual(expected, upper);
    }

    [TestMethod]
    [DataRow("a", "b", -1)]
    [DataRow("b", "a", 1)]
    [DataRow("ab", "ab", 0)]
    [DataRow("a", "ab", -1)]
    [DataRow("ab", "a", 1)]
    [DataRow("B", "a", -1)]
    [DataRow("\uFF21", "\U0001F600", -1, DisplayName = "U+FF21 before a surrogate pair")]
    [DataRow("\U0001F600", "\uFF21", 1, DisplayName = "A surrogate pair after U+FF21")]
    [DataRow("\uD7FF", "\U0001F600", -1, DisplayName = "U+D7FF before a surrogate pair")]
    [DataRow("\U0001F600", "\U0001F601", -1, DisplayName = "Two pairs")]
    public void CompareCodePoints_TwoStrings_OrdersByCodePoint(string left, string right, int expected)
    {
        int comparison = PythonStrSorting.CompareCodePoints(left, right);

        Assert.AreEqual(expected, Math.Sign(comparison));
    }
}
