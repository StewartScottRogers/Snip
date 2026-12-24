using Snip.Fzf.Terminal.Ansi;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfListItemTests
{
    [TestMethod]
    public void FromAnsi_ColouredText_KeepsTheColoursInRunes()
    {
        FzfListItem item = FzfListItem.FromAnsi("日\u001b[31mred\u001b[0m and \u001b[1mbold");

        Assert.AreEqual("日red and bold", item.Text);
        CollectionAssert.AreEqual(
            new[]
            {
                new FzfColourSpan(new FzfRuneRange(1, 4), new CellStyle(TerminalColour.FromAnsi(1), TerminalColour.Default, CellAttributes.None)),
                new FzfColourSpan(new FzfRuneRange(9, 13), new CellStyle(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold)),
            },
            item.Colours.ToArray());
    }

    [TestMethod]
    public void FromAnsi_ALineAfterOneThatLeftColoursOpen_BeginsInThem()
    {
        FzfAnsiState redOnBlue = FzfAnsiState.None.AfterLine("x\e[31;44m");
        CellStyle style = new(TerminalColour.FromAnsi(1), TerminalColour.FromAnsi(4), CellAttributes.None);

        Assert.AreEqual(new FzfColourSpan(new FzfRuneRange(0, 5), style), FzfListItem.FromAnsi("plain", redOnBlue).Colours.Single());
        Assert.AreEqual(new FzfColourSpan(new FzfRuneRange(0, 1), style), FzfListItem.FromAnsi("a\e[mb", redOnBlue).Colours.Single());
        Assert.IsEmpty(FzfListItem.FromAnsi(string.Empty, redOnBlue).Colours);
        Assert.AreEqual(TerminalColour.FromAnsi(4), FzfListItem.FromAnsi("a\e[K", redOnBlue).LineFills[1]);
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfListItem.FromAnsi(null!, redOnBlue));
    }

    [TestMethod]
    public void FromAnsi_PlainText_HasNoColours()
    {
        FzfListItem item = FzfListItem.FromAnsi("plain");

        Assert.AreEqual("plain", item.Text);
        Assert.IsEmpty(item.Colours);
        Assert.IsNull(item.MatchPositions);
        Assert.IsEmpty(item.NthRanges);
        Assert.IsFalse(item.IsSelected);
    }

    [TestMethod]
    public void FromAnsi_ErasedLines_FillsAfterEachLineFeedAndAtTheEnd()
    {
        FzfListItem item = FzfListItem.FromAnsi("\e[44ma\e[K\nb\e[0m\e[41m日\e[K");

        Assert.AreEqual("a\nb日", item.Text);
        CollectionAssert.AreEquivalent(
            new Dictionary<int, TerminalColour> { [2] = TerminalColour.FromAnsi(4), [4] = TerminalColour.FromAnsi(1) },
            item.LineFills.ToDictionary());
    }

    [TestMethod]
    [DataRow("a\e[K\n")]
    [DataRow("\e[44ma\e[1K\n")]
    [DataRow("\e[44ma\e[2K\n")]
    [DataRow("\e[44ma\n")]
    public void FromAnsi_NothingErasedUnderABackground_FillsNoLine(string text) => Assert.IsEmpty(FzfListItem.FromAnsi(text).LineFills);

    [TestMethod]
    public void FromAnsi_LineFeedInColouredText_IsNotColoured()
    {
        FzfListItem item = FzfListItem.FromAnsi("\e[44mab\ncd");

        CollectionAssert.AreEqual(new[] { new FzfRuneRange(0, 2), new FzfRuneRange(3, 5) }, item.Colours.Select(colour => colour.Range).ToArray());
    }

    [TestMethod]
    [DataRow("a\e[31", "a31")]
    [DataRow("a\e]0;title\ab", "ab")]
    [DataRow("a\e]8;;x\e\\b\e]8;;\e\\", "ab")]
    [DataRow("a\e(Bb\ec", "ab")]
    [DataRow("ab\bc", "ac")]
    public void FromAnsi_OtherSequences_AreTakenOutAsFzfDoes(string text, string expected) => Assert.AreEqual(expected, FzfListItem.FromAnsi(text).Text);
}
