using System.Text;

namespace Snip.Ripgrep;

[TestClass]
public sealed class EscapedTextTests
{
    [TestMethod]
    [DataRow(@"a\tb\n\r\0\\", "a\tb\n\r\0\\")]
    [DataRow(@"\x41\x7a", "Az")]
    [DataRow(@"\u{41}\x4\q\", @"\u{41}\x4\q\")]
    [DataRow("", "")]
    public void Unescape_Text_ReadsOnlyRgsEscapes(string text, string expected) =>
        Assert.AreEqual(expected, Encoding.Latin1.GetString(EscapedText.Unescape(text)));

    [TestMethod]
    public void Unescape_ByteAbove7F_IsOneByte() => CollectionAssert.AreEqual(new byte[] { 0xFF, 0xC3, 0xA9 }, EscapedText.Unescape(@"\xFFé"));
}
