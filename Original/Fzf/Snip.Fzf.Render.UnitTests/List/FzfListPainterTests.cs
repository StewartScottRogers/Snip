using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfListPainterTests
{
    [TestMethod]
    public void Paint_PlainListWithPointerOnSecondRow_DrawsPointerAndGutters()
    {
        FzfListView view = new([new FzfListItem("alpha"), new FzfListItem("beta"), new FzfListItem("gamma")], 1);
        FzfStyles styles = ListPainting.StylesOf();

        ScreenFrame frame = ListPainting.Paint(view, 10, 3, "--layout=reverse-list");

        Assert.AreEqual("▌ alpha   \n▌ beta    \n▌ gamma   ", frame.ToString());
        Assert.AreEqual(styles.Gutter, frame[0, 0].Style);
        Assert.AreEqual(styles.CurrentPointer, frame[1, 0].Style);
        Assert.AreEqual(styles.CurrentMarkerBlank, frame[1, 1].Style);
        Assert.AreEqual(styles.CurrentText, frame[1, 2].Style);
        Assert.AreEqual(CellStyle.Default, frame[1, 6].Style);
        Assert.AreEqual(styles.ListText, frame[2, 2].Style);
    }

    [TestMethod]
    public void Paint_DefaultLayout_GrowsUpwardsAndBlanksTheRowsLeft()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b")], 0);
        ScreenFrame frame = new(new TerminalSize(6, 4));
        frame.Put(0, 0, new ScreenCell("x", 1, CellStyle.Default));
        frame.Put(0, 5, new ScreenCell("|", 1, CellStyle.Default));
        (FzfListSettings settings, FzfStyles styles) = ListPainting.Of();

        new FzfListPainter(settings, styles).Paint(frame, new FzfListArea(0, 0, 4, 6), view with { ScrollbarColumns = 1 });

        Assert.AreEqual("     |\n      \n▌ b   \n▌ a   ", frame.ToString());
    }

    [TestMethod]
    public void Paint_AreaInsideFrame_DrawsOnlyInsideIt()
    {
        FzfListView view = new([new FzfListItem("abc")], -1);
        ScreenFrame frame = new(new TerminalSize(10, 3));
        (FzfListSettings settings, FzfStyles styles) = ListPainting.Of("--layout=reverse");

        new FzfListPainter(settings, styles).Paint(frame, new FzfListArea(1, 3, 1, 6), view);

        Assert.AreEqual("          \n   ▌ abc  \n          ", frame.ToString());
    }

    [TestMethod]
    public void Paint_MoreItemsThanRows_StopsAtTheLastRow()
    {
        FzfListView view = new([new FzfListItem("a"), new FzfListItem("b"), new FzfListItem("c")], 0);

        ScreenFrame frame = ListPainting.Paint(view, 4, 2, "--layout=reverse");

        Assert.AreEqual("▌ a \n▌ b ", frame.ToString());
    }

    [TestMethod]
    public void Paint_RowPainterThatTakesTheItem_DrawsItInsteadOfTheSingleLine()
    {
        FzfListView view = new([new FzfListItem("two"), new FzfListItem("one")], -1);
        ScreenFrame frame = new(new TerminalSize(5, 4));
        (FzfListSettings settings, FzfStyles styles) = ListPainting.Of("--layout=reverse");
        TwoLinePainter twoLines = new();

        new FzfListPainter(settings, styles, [twoLines]).Paint(frame, new FzfListArea(0, 0, 4, 5), view);

        Assert.AreEqual("two  \ntwo  \n▌ one\n     ", frame.ToString());
        Assert.AreEqual(2, twoLines.Asked);
    }

    /// <summary>Draws a result named "two" on two lines, its text at the left edge, and leaves the rest to the list.</summary>
    private sealed class TwoLinePainter : IFzfListRowPainter
    {
        public int Asked { get; private set; }

        public bool Paints(FzfListRow row)
        {
            Asked++;
            return row.Item.Text == "two";
        }

        public int Paint(ScreenFrame frame, FzfListRow row)
        {
            for (int line = 0; line < 2; line++)
            {
                for (int column = 0; column < 3; column++)
                {
                    frame.Put(row.FrameRowOf(row.Line + line), column, new ScreenCell(row.Item.Text[column].ToString(), 1, CellStyle.Default));
                }
            }

            return 2;
        }
    }
}
