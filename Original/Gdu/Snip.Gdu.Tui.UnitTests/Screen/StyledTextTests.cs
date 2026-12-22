namespace Snip.Gdu.Tui.Screen;

[TestClass]
public sealed class StyledTextTests
{
    [TestMethod]
    [DataRow("aé界", 4)]
    [DataRow("e\u0301", 1)]
    [DataRow("a\e[31m\nb", 6)]
    [DataRow("\u0301\u200b\u2028\u2029\u20dd", 0)]
    public void Append_CountsColumnsAndDropsWhatTakesNone(string text, int expectedWidth)
    {
        StyledText styled = new StyledText().Append(text, default);

        Assert.AreEqual(expectedWidth, styled.Width);
        Assert.IsFalse(styled.Cells.Any(cell => cell.Text.Any(char.IsControl)));
    }

    [TestMethod]
    [DataRow("Error reading file: unexpected end", 20, "Error reading file: |unexpected end")]
    [DataRow("one two", 3, "one| |two")]
    [DataRow("abcdef", 4, "abcd|ef")]
    [DataRow("a  b", 3, "a  |b")]
    [DataRow("/home/ab/cd", 9, "/home/ab/|cd")]
    [DataRow("aa/1 aa-1", 4, "aa/1| |aa-1")]
    [DataRow("aa- b", 4, "aa- |b")]
    [DataRow("a界界", 4, "a界|界")]
    [DataRow("", 4, "")]
    [DataRow("abc", 0, null)]
    public void Wrap_BreaksAfterTheLastBreakThatFits(string text, int width, string? expected)
    {
        IReadOnlyList<StyledText> lines = new StyledText().Append(text, default).Wrap(width);

        Assert.AreEqual(expected, lines.Count == 0 ? null : string.Join('|', lines.Select(line => string.Concat(line.Cells.Select(cell => cell.Text)))));
    }
}
