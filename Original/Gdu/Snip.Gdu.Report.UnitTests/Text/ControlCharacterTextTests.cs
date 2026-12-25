namespace Snip.Gdu.Report.Text;

[TestClass]
public sealed class ControlCharacterTextTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow("\0\u0001\a\b\n\v\f\r\u001b\u001f", "\\x00\\x01\\a\\b\\n\\v\\f\\r\\x1b\\x1f")]
    [DataRow("~\u007f\u0080\u0085\u009b\u009f\u00a0", "~\\x7f\\u0080\\u0085\\u009b\\u009f\u00a0")]
    [DataRow("a\tb \\ \" ' \u202E\u200D \u2028é", "a\tb \\ \" ' \u202E\u200D \u2028é")]
    public void Format_Text_WritesOnlyControlCharactersAsGoQuotesThem(string text, string expected)
    {
        Assert.AreEqual(expected, ControlCharacterText.Format(text));
    }

    /// <summary>A byte outside UTF-8 is held as a low surrogate alone; one after a high surrogate is half of a character.</summary>
    [TestMethod]
    public void Format_ByteOutsideUtf8_IsTextWhenATerminalCouldTakeItForAControl()
    {
        Assert.AreEqual("\\x80\\x9b\\x9f", ControlCharacterText.Format("\uDC80\uDC9B\uDC9F"));
        Assert.AreEqual("a\\x9b", ControlCharacterText.Format("a\uDC9B"));
        Assert.AreEqual("\uDCA0\uDCFF", ControlCharacterText.Format("\uDCA0\uDCFF"));
        Assert.AreEqual("\U0001F480\\x80", ControlCharacterText.Format("\U0001F480\uDC80"));
    }

    [TestMethod]
    public void Format_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ControlCharacterText.Format(null!));
    }
}
