using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins NonprintableRenderer to bat 0.27.0's -A output, measured byte for byte from the binary.</summary>
[TestClass]
public sealed class NonprintableRendererTests
{
    private const string ControlLine = "a\tb\u0001\u001B[31mX\u007F \u00C3\u00A9\r\n";

    [TestMethod]
    [DataRow(ControlLine, 4, "a├─┤b␁␛[31mX␡·\\u{e9}␍␊\n")]
    [DataRow("\tq\u00FF\n", 4, "├──┤q\\xFF␊\n")]
    [DataRow("ab\tc\n", 4, "ab├┤c␊\n")]
    [DataRow(ControlLine, 0, "a├─┤b␁␛[31mX␡·\\u{e9}␍␊\n")]
    [DataRow(ControlLine, 8, "a├─────┤b␁␛[31mX␡·\\u{e9}␍␊\n")]
    [DataRow("\tq\u00FF\n", 8, "├──────┤q\\xFF␊\n")]
    [DataRow("ab\tc\n", 8, "ab├────┤c␊\n")]
    [DataRow("x\u0000y\n", 4, "x␀y␊\n")]
    [DataRow("PK\u0003\u0004abc\n", 4, "PK␃␄abc␊\n")]
    [DataRow("\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000", 4, "\\xFF\\xFEa␀├┤␀b␀␊\n␀")]
    [DataRow("abc\td", 4, "abc↹d")]
    [DataRow("\u00E2\u0080", 4, "\\xE2\\x80")]
    [DataRow("\u00F0\u009F\u0098\u0080", 4, "\\u{1f600}")]
    public void Render_UnicodeNotation_MatchesBat(string line, int tabWidth, string expected)
    {
        Assert.AreEqual(expected, NonprintableRenderer.Render(Latin1.Bytes(line), tabWidth, NonprintableNotation.Unicode));
    }

    [TestMethod]
    [DataRow(ControlLine, "a├─┤b^A^[[31mX^?·\\u{e9}^M^J\n")]
    [DataRow("\tq\u00FF\n", "├──┤q\\xFF^J\n")]
    [DataRow("ab\tc\n", "ab├┤c^J\n")]
    public void Render_CaretNotation_MatchesBat(string line, string expected)
    {
        Assert.AreEqual(expected, NonprintableRenderer.Render(Latin1.Bytes(line), 4, NonprintableNotation.Caret));
    }
}
