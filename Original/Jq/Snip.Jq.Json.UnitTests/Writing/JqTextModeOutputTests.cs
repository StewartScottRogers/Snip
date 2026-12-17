using System.Text;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// The Windows build's text-mode output, as measured from jq-1.8.2: <c>jq .</c> writes CR LF where
/// <c>jq -b .</c> (and jq on Linux and macOS) writes LF, and <c>jq -r</c> on a string holding LF CR
/// writes CR LF CR.
/// </summary>
[TestClass]
public sealed class JqTextModeOutputTests
{
    [TestMethod]
    [DataRow("{\n  \"a\": 1\n}\n", "{\r\n  \"a\": 1\r\n}\r\n")]
    [DataRow("\n\r\t\n", "\r\n\r\t\r\n")]
    [DataRow("x\0", "x\0")]
    [DataRow("", "")]
    public void Translate_TextModeOutput_WritesCarriageReturnBeforeEachLineFeed(string written, string expected)
    {
        byte[] translated = JqTextModeOutput.Translate(Encoding.Latin1.GetBytes(written));

        Assert.AreEqual(expected, Encoding.Latin1.GetString(translated));
    }
}
