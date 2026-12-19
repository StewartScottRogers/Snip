namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfDisplayWidthTests
{
    [TestMethod]
    [DataRow("", 0)]
    [DataRow("a", 1)]
    [DataRow("abc", 3)]
    [DataRow("中", 2)]
    [DataRow("e\u0301", 1)]
    [DataRow("\u0301", 0)]
    [DataRow("\t", 0)]
    [DataRow("\u2764\uFE0F", 2)]
    [DataRow("\U0001F600", 2)]
    public void Of_Text_CountsEachGraphemeByItsFirstVisibleCharacter(string text, int expected)
    {
        int width = FzfDisplayWidth.Of(text);

        Assert.AreEqual(expected, width);
    }
}
