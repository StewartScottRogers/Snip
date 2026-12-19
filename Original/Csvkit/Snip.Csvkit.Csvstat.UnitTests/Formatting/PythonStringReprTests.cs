using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.UnitTests.Formatting;

/// <summary><c>repr(str)</c> pinned from CPython 3.14's <c>unicode_repr</c> and <c>Py_UNICODE_ISPRINTABLE</c>.</summary>
[TestClass]
public sealed class PythonStringReprTests
{
    [TestMethod]
    [DataRow("a'b", "\"a'b\"", DisplayName = "A single quote and no double quote: double quotes")]
    [DataRow("a'\"b", "'a\\'\"b'", DisplayName = "Both quotes: single quotes, the single one escaped")]
    [DataRow("\t\n\r\\", "'\\t\\n\\r\\\\'", DisplayName = "Named escapes")]
    [DataRow("\u0001", "'\\x01'", DisplayName = "A control character")]
    [DataRow("\u00a0", "'\\xa0'", DisplayName = "A non-breaking space is not printable")]
    [DataRow("\u2028", "'\\u2028'", DisplayName = "A line separator")]
    [DataRow("\U000E0001", "'\\U000e0001'", DisplayName = "A format character past the BMP")]
    [DataRow("\u00e9 x", "'\u00e9 x'", DisplayName = "Printable characters and a space are kept")]
    public void Repr_Text_QuotesAsPython(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStringRepr.Repr(text));
    }
}
