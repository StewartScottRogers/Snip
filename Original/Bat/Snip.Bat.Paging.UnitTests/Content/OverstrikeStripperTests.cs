using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins OverstrikeStripper to bat 0.27.0's <c>-l man</c> output.</summary>
[TestClass]
public sealed class OverstrikeStripperTests
{
    [TestMethod]
    [DataRow("x\bxab_\bc\n", "xabc\n")]
    [DataRow("\b\ba\n", "a\n")]
    [DataRow("a😀\bb", "ab")]
    [DataRow("plain\n", "plain\n")]
    public void Strip_Backspaces_DeleteTheCharacterBeforeThem(string line, string expected)
    {
        Assert.AreEqual(expected, OverstrikeStripper.Strip(line));
    }

    [TestMethod]
    public void Strip_NullLine_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OverstrikeStripper.Strip(null!));
    }
}
