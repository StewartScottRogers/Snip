using System.Text;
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
    [DataRow("ab", "b'ab'")]
    [DataRow("", "b''")]
    [DataRow("'", "b\"'\"")]
    [DataRow("\"", "b'\"'")]
    [DataRow("'\"", "b'\\'\"'")]
    [DataRow("\t\n\r\\", @"b'\t\n\r\\'")]
    [DataRow("\0\u001F ~\u007F\u00FF", @"b'\x00\x1f ~\x7f\xff'")]
    public void BytesRepr_Bytes_QuotesAndEscapesAsPython(string latin1, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.BytesRepr(Encoding.Latin1.GetBytes(latin1)));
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
