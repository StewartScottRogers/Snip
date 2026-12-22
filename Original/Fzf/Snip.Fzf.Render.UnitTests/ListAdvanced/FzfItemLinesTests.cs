using System.Text;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfItemLinesTests
{
    [TestMethod]
    [DataRow("one two three", "one two |three", true)]
    [DataRow("one two three", "one two th|ree", false)]
    [DataRow("a\tbcdefghijk", "a\t|bcdefghi|jk", true)]
    [DataRow("abcdefghijklm no", "abcdefghij|klm no", true)]
    [DataRow("ab\nabcdefghijkl\n", "ab\n|abcdefghij|kl\n|", false)]
    public void Of_WrappedText_BreaksWhereItPassesTheColumns(string text, string expected, bool atWords)
    {
        Rune[] runes = [.. text.EnumerateRunes()];
        FzfAdvancedListSettings settings = FzfAdvancedListSettings.Default with { MultiLine = true, Wrap = true, WrapAtWords = atWords };

        (IReadOnlyList<FzfRuneRange> lines, bool overflows) = FzfItemLines.Of(runes, 10, 9, settings);

        Assert.AreEqual(expected, string.Join('|', lines.Select(line => string.Concat(runes[line.Start..line.End]))));
        Assert.IsFalse(overflows);
    }

    [TestMethod]
    public void Of_CharactersWiderThanTheLine_TakesOneEach()
    {
        Rune[] runes = [.. "日本".EnumerateRunes()];

        (IReadOnlyList<FzfRuneRange> lines, _) = FzfItemLines.Of(runes, 1, 9, FzfAdvancedListSettings.Default with { MultiLine = true, Wrap = true });

        CollectionAssert.AreEqual(new[] { new FzfRuneRange(0, 1), new FzfRuneRange(1, 2), new FzfRuneRange(2, 2) }, lines.ToArray());
    }

    [TestMethod]
    public void Shown_LineBreaks_AreSigns() => Assert.AreEqual("a␍␊b", string.Concat(FzfItemLines.Shown([.. "a\r\nb".EnumerateRunes()])));
}
