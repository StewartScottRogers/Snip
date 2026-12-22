using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Query;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The word at a click; the tab and wide character cases were measured as <see cref="MouseHarness"/> says.</summary>
[TestClass]
public sealed class FzfClickedWordsTests
{
    [TestMethod]
    [DataRow("a\tb\tc", "\t", 9, "b 2")]
    [DataRow("a\tb\tc", "\t", 2, null)]
    [DataRow("あい foo bar", null, 6, "bar 3..")]
    [DataRow("あい foo bar", null, 7, "bar 3..")]
    [DataRow("あい foo bar", null, 10, null)]
    [DataRow("\u001b[31mfoo\u001b[m bar", null, 5, "bar 2..")]
    [DataRow("  foo bar", null, 2, null)]
    [DataRow("  foo bar", null, 3, "foo 1")]
    [DataRow("a, b", ",", 2, "a, 1", DisplayName = "the delimiter belongs to the word")]
    [DataRow("a, b", ",", 3, " b 2..", DisplayName = "and so does the blank after it")]
    [DataRow("a, b", ",", 4, " b 2..")]
    [DataRow("éé foo bar", null, 2, "éé 1")]
    [DataRow("éé foo bar", null, 3, "foo 2")]
    [DataRow("éé foo bar", null, 7, "bar 3..")]
    [DataRow("", null, 1, null)]
    public void InHeader_AtAColumn_GivesTheWordAndItsField(string line, string? delimiter, int column, string? expected)
    {
        FzfHeaderText header = new([line], [], FzfLayout.Default, FzfFieldDelimiter.FromOption(delimiter), 8);

        FzfClickedHeaderWord? word = FzfClickedWords.InHeader(header, 1, column);

        Assert.AreEqual(expected, word is null ? null : $"{word.Word} {word.Nth}");
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    public void InHeaderAndInFooter_OutsideTheLines_GiveNothing(int line)
    {
        Assert.IsNull(FzfClickedWords.InHeader(new(["foo"], [], FzfLayout.Reverse, FzfFieldDelimiter.Awk, 8), line, 1));
        Assert.IsNull(FzfClickedWords.InFooter(["foo"], 8, line, 1));
    }

    [TestMethod]
    public void InFooter_WithTabsAndColours_FindsTheWordWhereItIsDrawn() =>
        Assert.AreEqual("bar", FzfClickedWords.InFooter(["\u001b[1mfoo\u001b[m\tbar"], 8, 1, 9));

    [TestMethod]
    public void InHeaderAndInFooter_RefuseNull()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfClickedWords.InHeader(null!, 1, 1));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfClickedWords.InFooter(null!, 8, 1, 1));
    }
}
