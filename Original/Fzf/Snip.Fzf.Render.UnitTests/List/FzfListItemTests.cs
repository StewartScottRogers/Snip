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
    public void FromAnsi_PlainText_HasNoColours()
    {
        FzfListItem item = FzfListItem.FromAnsi("plain");

        Assert.AreEqual("plain", item.Text);
        Assert.IsEmpty(item.Colours);
        Assert.IsNull(item.MatchPositions);
        Assert.IsEmpty(item.NthRanges);
        Assert.IsFalse(item.IsSelected);
    }
}
