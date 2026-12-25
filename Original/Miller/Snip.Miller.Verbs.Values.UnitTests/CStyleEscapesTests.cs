namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, but for the lone backslash at the end, which mlr cannot be given on Windows and which its source keeps.</summary>
[TestClass]
public sealed class CStyleEscapesTests
{
    [TestMethod]
    [DataRow("plain é", "plain é")]
    [DataRow("\\a\\b\\f\\n\\r\\t\\v\\\\\\'\\\"\\?", "\a\b\f\n\r\t\v\\'\"?")]
    [DataRow("<\\101\\x41\\X4a>", "<AAJ>")]
    [DataRow("\\u00e9\\U0001f600", "é\U0001f600")]
    [DataRow("\\xc3\\xa9", "é")]
    [DataRow("\\541", "a")]
    [DataRow("\\1\\q\\18\\x4\\u12", "\\1\\q\\18\\x4\\u12")]
    [DataRow("\\ud800\\Uffffffff", "\\ud800\\Uffffffff")]
    [DataRow("\\\\t", "\\t")]
    [DataRow("end\\", "end\\")]
    [DataRow("\\é", "\\é")]
    public void Replace_Escapes_GivesWhatTheyStandFor(string text, string expected) =>
        Assert.AreEqual(expected, CStyleEscapes.Replace(text));

    [TestMethod]
    public void Replace_NumberOfAByte_GivesTheByte() => Assert.AreEqual("a\udcff", CStyleEscapes.Replace("a\\xff"));
}
