using System.Text;

namespace Snip.Jq.Json.Writing;

/// <summary>Strings as jq-1.8.2 quotes them, measured with <c>jq -c .</c> and <c>jq -a -c .</c>.</summary>
[TestClass]
public sealed class JqStringTextTests
{
    private const string Input = "a\u00e9\U0001F600\u0000\u001f\u007f\u0080\b\f\n\r\t/\u2028<>&\u00ff\"\\";

    [TestMethod]
    public void AppendQuoted_WithoutAscii_EscapesOnlyControlCharactersQuoteAndBackslash()
    {
        StringBuilder output = new();

        JqStringText.AppendQuoted(Input, ascii: false, output);

        Assert.AreEqual("\"a\u00e9\U0001F600\\u0000\\u001f\\u007f\u0080\\b\\f\\n\\r\\t/\u2028<>&\u00ff\\\"\\\\\"", output.ToString());
    }

    [TestMethod]
    public void AppendQuoted_WithAscii_EscapesEveryCharacterPastAsciiInLowerCaseHex()
    {
        StringBuilder output = new();

        JqStringText.AppendQuoted(Input, ascii: true, output);

        Assert.AreEqual("\"a\\u00e9\\ud83d\\ude00\\u0000\\u001f\\u007f\\u0080\\b\\f\\n\\r\\t/\\u2028<>&\\u00ff\\\"\\\\\"", output.ToString());
    }
}
