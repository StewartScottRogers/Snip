using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins TabExpander to bat 0.27.0's decorated --tabs output, measured from the binary.</summary>
[TestClass]
public sealed class TabExpanderTests
{
    [TestMethod]
    [DataRow("\u001B[31mred\u001B[0m\tz\n", 4, "\u001B[31mred\u001B[0m z\n", 6)]
    [DataRow("\u001B[31mred\u001B[0m\tz\n", 3, "\u001B[31mred\u001B[0m   z\n", 8)]
    [DataRow("a\tb\n", 4, "a   b\n", 6)]
    [DataRow("\tq\n", 4, "    q\n", 6)]
    [DataRow("ab\tc\n", 3, "ab c\n", 5)]
    [DataRow("\u00E9\tx\n", 4, "\u00E9  x\n", 6)]
    [DataRow("\u001B[\U0001F600\ty\n", 4, "\u001B[\U0001F600    y\n", 6)]
    [DataRow("x\u001B(\tB\U0001F600\ty", 4, "x\u001B(\tB\U0001F600  y", 9)]
    [DataRow("a\tb\n", 0, "a\tb\n", 4)]
    [DataRow("", 4, "", 0)]
    public void Expand_Line_MatchesBat(string text, int width, string expected, int expectedCursor)
    {
        int cursor = 0;

        string actual = TabExpander.Expand(text, width, ref cursor);

        Assert.AreEqual(expected, actual);
        Assert.AreEqual(expectedCursor, cursor);
    }

    [TestMethod]
    public void Expand_CursorCarriedFromEarlierStretch_ContinuesTheTabStops()
    {
        int cursor = 2;

        string actual = TabExpander.Expand("\tx", 4, ref cursor);

        Assert.AreEqual("  x", actual);
        Assert.AreEqual(5, cursor);
    }
}
