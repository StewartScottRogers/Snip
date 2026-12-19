namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>Pins CPython's <c>repr()</c> of a <c>str</c> for the names SQLAlchemy quotes in its messages.</summary>
[TestClass]
public sealed class PythonStringReprTests
{
    /// <summary>Quotes chosen as CPython chooses them, and escapes for backslash, tab, newline, carriage return and control characters.</summary>
    [TestMethod]
    [DataRow("abc", "'abc'")]
    [DataRow("it's", "\"it's\"")]
    [DataRow("it's \"x\"", "'it\\'s \"x\"'")]
    [DataRow("a\\b\tc\nd\re", "'a\\\\b\\tc\\nd\\re'")]
    [DataRow("\u0001\u007f\u00e9", "'\\x01\\x7f\u00e9'")]
    public void Repr_Text_WritesPythonsRepr(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStringRepr.Repr(text));
    }
}
