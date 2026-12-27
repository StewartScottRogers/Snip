namespace Snip.Miller;

[TestClass]
public sealed class MillerMessageWriterTests
{
    [TestMethod]
    [DataRow("a\u0000\u001b\u007f\u0085b\n", "a^@^[^?\\u0085b\n")]
    [DataRow("tab\tline\r\nend", "tab\tline\r\nend")]
    [DataRow("over\rwrite\r", "over^Mwrite^M")]
    public void Write_Message_WritesControlCharactersAsText(string message, string expected)
    {
        using StringWriter terminal = new();
        using MillerMessageWriter writer = new(terminal);

        writer.Write(message);

        Assert.AreEqual(expected, terminal.ToString());
    }

    [TestMethod]
    public void Write_ByteThatIsNotUtf8_IsTextWhenATerminalMayObeyIt()
    {
        using StringWriter terminal = new();
        using MillerMessageWriter writer = new(terminal);

        writer.Write("byte\udc9b, letter\udce9, pair \ud800\udc80");

        Assert.AreEqual("byte\\x9b, letter\udce9, pair \ud800\udc80", terminal.ToString());
    }

    [TestMethod]
    public void Write_CharactersAndNothing_GoThroughTheSameReplacement()
    {
        using StringWriter terminal = new();
        using MillerMessageWriter writer = new(terminal);

        writer.Write('\u001b');
        writer.Write((string?)null);
        writer.Write(['\u007f', 'x']);
        writer.Flush();

        Assert.AreEqual("^[^?x", terminal.ToString());
        Assert.AreEqual(terminal.Encoding, writer.Encoding);
    }
}
