using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class NameWidthTests
{
    [TestMethod]
    [DataRow("a.txt", 5)]
    [DataRow("", 0)]
    [DataRow("日本.txt", 8)]
    [DataRow("e\u0301", 1)]
    [DataRow("\uE5FF", 1)]
    [DataRow("\U000F086F", 1)]
    [DataRow("a\u200Bb", 2)]
    [DataRow("a\u0007", 1)]
    [DataRow("\uAC00\U0001F600", 4)]
    public void Of_Text_CountsTerminalColumns(string text, int expected)
    {
        int width = NameWidth.Of(text);

        Assert.AreEqual(expected, width);
    }

    [TestMethod]
    public void Of_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => NameWidth.Of(null!));
    }
}
