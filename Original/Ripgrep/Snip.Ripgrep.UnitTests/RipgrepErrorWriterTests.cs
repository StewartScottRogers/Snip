namespace Snip.Ripgrep;

[TestClass]
public sealed class RipgrepErrorWriterTests
{
    private const string Text = "a\u001b\tb\r\nc\rd\u007f\u009b\ne\u202e";

    [TestMethod]
    [DataRow(true, "a\uFFFD\uFFFDb\uFFFD\uFFFDc\uFFFDd\uFFFD\uFFFD\uFFFDe\u202e\n")]
    [DataRow(false, Text + "\n")]
    public void WriteLine_AtATerminal_ReplacesEveryControlCharacter(bool isTerminal, string expected) =>
        Assert.AreEqual(expected, Written(isTerminal, writer => writer.WriteLine(Text)));

    [TestMethod]
    [DataRow(true, "a\uFFFD\tb\r\nc\uFFFDd\uFFFD\uFFFD\ne\u202e\n")]
    [DataRow(false, Text + "\n")]
    public void WriteLines_AtATerminal_KeepsLineEndsAndTabs(bool isTerminal, string expected) =>
        Assert.AreEqual(expected, Written(isTerminal, writer => writer.WriteLines(Text)));

    private static string Written(bool isTerminal, Action<RipgrepErrorWriter> write)
    {
        using StringWriter error = new();
        write(new RipgrepErrorWriter(error, isTerminal));
        return error.ToString();
    }
}
