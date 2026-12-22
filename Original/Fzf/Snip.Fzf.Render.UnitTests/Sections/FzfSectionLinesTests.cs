namespace Snip.Fzf.Render.Sections;

/// <summary><see cref="FzfSectionLines.Of"/> and <see cref="FzfAnsiLines"/>: option text to lines.</summary>
[TestClass]
public sealed class FzfSectionLinesTests
{
    [TestMethod]
    [DataRow(null, "")]
    [DataRow("a", "a")]
    [DataRow("a\nb", "a|b")]
    [DataRow("a\nb\n", "a|b")]
    [DataRow("a\n\n", "a|")]
    public void Of_Text_SplitsAtLineFeedsLessOneAtTheEnd(string? text, string expected) =>
        Assert.AreEqual(expected, string.Join('|', FzfSectionLines.Of(text)));

    [TestMethod]
    public void AnsiLinesOf_UnfinishedOperatingSystemCommand_GivesAnEmptyLineAndGoesOn()
    {
        string[] texts = [.. FzfAnsiLines.Of(["\u001b]0;title", "next"]).Select(item => item.Text)];

        CollectionAssert.AreEqual(new[] { "", "next" }, texts);
    }
}
