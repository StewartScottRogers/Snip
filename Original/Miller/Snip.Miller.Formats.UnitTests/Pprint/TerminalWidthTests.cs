namespace Snip.Miller.Formats.Pprint;

[TestClass]
public sealed class TerminalWidthTests
{
    [TestMethod]
    [DataRow("abc", 3)]
    [DataRow("é中", 3)]
    [DataRow("e\u0301", 1)]
    [DataRow("\u0007x", 1)]
    [DataRow("\U0001F600", 2)]
    public void Of_Text_CountsColumns(string text, int expected) => Assert.AreEqual(expected, TerminalWidth.Of(text));

    [TestMethod]
    public void WriteSpaces_NonPositive_WritesNothing()
    {
        using StringWriter output = new();

        TerminalWidth.WriteSpaces(output, 0);
        TerminalWidth.WriteSpaces(output, -2);
        TerminalWidth.WriteSpaces(output, 2);

        Assert.AreEqual("  ", output.ToString());
    }
}
