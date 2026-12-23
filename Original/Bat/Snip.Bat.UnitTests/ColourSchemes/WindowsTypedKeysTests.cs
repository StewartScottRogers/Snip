using System.Text;

namespace Snip.Bat.ColourSchemes;

[TestClass]
public sealed class WindowsTypedKeysTests
{
    [TestMethod]
    [DataRow("ls é😀\r", "ls é😀\r")]
    [DataRow("a\u001b[Ab\u001b[1;5Cc\u001bOPd", "abcd")]
    [DataRow("\u001b", "\u001b")]
    public void Characters_LeavesOutCursorAndFunctionKeys(string typed, string expected)
    {
        Assert.AreEqual(expected, WindowsTypedKeys.Characters(Encoding.UTF8.GetBytes(typed)));
    }
}
