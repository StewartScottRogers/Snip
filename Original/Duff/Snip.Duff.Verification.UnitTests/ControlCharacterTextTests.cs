namespace Snip.Duff.Verification;

[TestClass]
public sealed class ControlCharacterTextTests
{
    [TestMethod]
    [DataRow("\u0001\u0007\b\n\v\f\r\u001b\u001f", @"\x01\x07\x08\x0A\x0B\x0C\x0D\x1B\x1F")]
    [DataRow("a\u007fb", @"a\x7Fb")]
    [DataRow("\u0080\u0085\u009b\u009f", @"\x80\x85\x9B\x9F")]
    public void Format_ControlCharacters_AreHexadecimalText(string text, string expected) =>
        Assert.AreEqual(expected, ControlCharacterText.Format(text));

    // Around the control characters, and characters that snip find writes as text because fd does (ADR-0415).
    [TestMethod]
    [DataRow("")]
    [DataRow("a\tb ~\u00a0\u00e9")]
    [DataRow("bidi\u202etxt.exe\u200b\ufeff")]
    [DataRow(@"back\x1Bslash")]
    [DataRow("\U0001F480")]
    public void Format_EverythingElse_IsUnchanged(string text) => Assert.AreEqual(text, ControlCharacterText.Format(text));

    // A name on Windows can hold one. A [DataRow] cannot: its text is stored as UTF-8.
    [TestMethod]
    public void Format_HalfASurrogatePair_IsUnchanged()
    {
        string name = new(['a', '\ud83d', 'b', '\udc9b']);

        Assert.AreEqual(name, ControlCharacterText.Format(name));
    }

    [TestMethod]
    public void Format_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => ControlCharacterText.Format(null!));
}
