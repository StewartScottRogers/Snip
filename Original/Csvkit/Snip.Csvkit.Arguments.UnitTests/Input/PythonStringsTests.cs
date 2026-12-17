using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Arguments.UnitTests.Input;

/// <summary>Python's <c>repr</c>, <c>str.split</c> and <c>str.isspace</c> for the csvkit tool libraries.</summary>
[TestClass]
public sealed class PythonStringsTests
{
    [TestMethod]
    [DataRow("b", "'b'")]
    [DataRow("", "''")]
    [DataRow("it's", "\"it's\"")]
    public void Repr_Text_QuotesAsPython(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.Repr(text));
    }

    [TestMethod]
    [DataRow("  a \t b  ", "a b")]
    [DataRow("a\u001Cb\u001Fc", "a b c")]
    [DataRow("a\u00A0b\u3000c", "a b c")]
    [DataRow("   ", "")]
    [DataRow("", "")]
    [DataRow("one", "one")]
    public void NormalizeSpace_Text_JoinsTheSplitWordsWithOneSpace(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.NormalizeSpace(text));
    }

    [TestMethod]
    public void IsSpace_Character_MatchesPythonsIsspace()
    {
        Assert.IsTrue(PythonStrings.IsSpace('\u001D'));
        Assert.IsTrue(PythonStrings.IsSpace('\u0085'));
        Assert.IsFalse(PythonStrings.IsSpace('\u200B'));
        Assert.IsFalse(PythonStrings.IsSpace('a'));
    }
}
