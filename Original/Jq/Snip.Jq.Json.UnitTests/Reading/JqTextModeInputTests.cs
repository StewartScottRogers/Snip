namespace Snip.Jq.Json.Reading;

/// <summary>The Windows build's text-mode input, as measured from jq-1.8.2 (<c>jq -c -R .</c> and <c>-R -s</c>, with and without <c>-b</c>).</summary>
[TestClass]
public sealed class JqTextModeInputTests
{
    [TestMethod]
    [DataRow("a\r\nb\r\n", "a\nb\n")]
    [DataRow("a\rb\n", "a\rb\n")]
    [DataRow("a\u001ab\n", "a")]
    [DataRow("a\r", "a\r")]
    [DataRow("", "")]
    public void Translate_TextModeInput_GivesTheBytesJqSees(string input, string expected)
    {
        byte[] translated = JqTextModeInput.Translate(System.Text.Encoding.Latin1.GetBytes(input));

        Assert.AreEqual(expected, System.Text.Encoding.Latin1.GetString(translated));
    }
}
