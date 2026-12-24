namespace Snip.Fd.Output;

[TestClass]
public sealed class FdInvisibleTextTests
{
    [TestMethod]
    [DataRow("plain \u00E9\tname", "plain \u00E9\tname")]
    [DataRow("a\u001b[31m\n\u007f\u0085", "a\\x1B[31m\\x0A\\x7F\\x85")]
    [DataRow("a\u00AD\u200B\u202E\uFEFF", "a\\xAD\\u{200B}\\u{202E}\\u{FEFF}")]
    [DataRow("\U000E0041\U0001F600", "\\u{E0041}\U0001F600")]
    public void Escape_Text_WritesControlAndInvisibleCharactersAsText(string text, string expected)
    {
        Assert.AreEqual(expected, FdInvisibleText.Escape(text));
    }

    [TestMethod]
    public void Escape_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdInvisibleText.Escape(null!));
    }
}
