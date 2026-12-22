using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfListScrollbarTests
{
    [TestMethod]
    [DataRow(1, 0, 8, 0, 0, 0)]
    [DataRow(1, 8, 8, 0, 0, 0)]
    [DataRow(1, 16, 8, 0, 0, 4)]
    [DataRow(1, 16, 8, 4, 2, 4)]
    [DataRow(1, 16, 8, 8, 4, 4)]
    [DataRow(1, 1000, 8, 992, 7, 1)]
    [DataRow(3, 8, 8, 7, 0, 2)]
    [DataRow(3, 9, 8, 8, 6, 2)]
    public void SpanOf_List_FollowsTheScrollOffset(int averageLines, int total, int rows, int scrollOffset, int start, int length) =>
        Assert.AreEqual((start, length), FzfListScrollbar.SpanOf(averageLines, total, rows, scrollOffset));

    [TestMethod]
    public void Paint_NoScrollbarButARightNeighbour_LeavesTheLastColumnAlone()
    {
        ScreenFrame frame = new(new TerminalSize(6, 1));
        frame.Put(0, 5, new ScreenCell("x", 1, CellStyle.Default));
        (FzfAdvancedListSettings settings, Theme.FzfStyles styles) = AdvancedListMeasured.Of("--no-scrollbar");
        FzfAdvancedListView view = new(AdvancedListMeasured.Unqueried("abcdefgh"), 0) { HasRightNeighbour = true };

        new FzfAdvancedListPainter(settings, styles).Paint(frame, new FzfListArea(0, 0, 1, 6), view);

        Assert.AreEqual("▌ a··x", frame.ToString());
    }

    [TestMethod]
    public void Paint_ListWithoutColumns_DrawsNothing()
    {
        ScreenFrame frame = new(new TerminalSize(3, 1));
        (FzfAdvancedListSettings settings, Theme.FzfStyles styles) = AdvancedListMeasured.Of();

        new FzfAdvancedListPainter(settings, styles).Paint(frame, new FzfListArea(0, 0, 1, 0), new FzfAdvancedListView([], -1));

        Assert.AreEqual("   ", frame.ToString());
    }
}
