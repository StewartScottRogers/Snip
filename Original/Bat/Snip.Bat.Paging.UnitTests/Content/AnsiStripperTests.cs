using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins AnsiStripper to bat 0.27.0's --strip-ansi=always output, measured from the binary.</summary>
[TestClass]
public sealed class AnsiStripperTests
{
    [TestMethod]
    [DataRow("\u001B[31mred\u001B[0m\tz\n", "red\tz\n")]
    [DataRow("ab\u001B]8;;http://x\u0007L\u001B]8;;\u001B\\c\u001B(Bd\u001Bce\uFFFD\n", "abLcde\uFFFD\n")]
    [DataRow("\u00E9\tx\n", "\u00E9\tx\n")]
    [DataRow("\u009B31mA\tb\n", "A\tb\n")]
    [DataRow("a\u001B[31\n", "a\n")]
    [DataRow("a\u001B(\n", "a\n")]
    [DataRow("a\u001B\n", "a\n")]
    [DataRow("a\u001BPq\u001B\\b\u001B]0;t\u001B\u001Bc\r\n", "abc\r\n")]
    [DataRow("x\u001B(\tB\U0001F600\ty\u001B\U0001F600z\n", "xB\U0001F600\tyz\n")]
    [DataRow("\u001B[\U0001F600\ty\n", "\ty\n")]
    [DataRow("a\u009Dtitle\u009Cb\u0090q\u001B", "ab")]
    [DataRow("a\u001B]t", "a")]
    [DataRow("a\u001B]t\u001Bx", "a")]
    [DataRow("a\u001B[", "a")]
    [DataRow("a\u001B[1 qb", "ab")]
    [DataRow("a\u001B(", "a")]
    [DataRow("a\u001B( ", "a")]
    public void Strip_Line_MatchesBat(string line, string expected)
    {
        Assert.AreEqual(expected, AnsiStripper.Strip(line));
    }
}
