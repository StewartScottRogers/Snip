using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfListRowTests
{
    [TestMethod]
    [DataRow(0, true)]
    [DataRow(-1, false)]
    public void IsCurrent_CursorIndex_SaysWhetherTheCursorIsOnIt(int currentIndex, bool current)
    {
        FzfListView view = new([new FzfListItem("a")], currentIndex);

        FzfListRow row = new(view.Items[0], 0, 0, new FzfListArea(0, 0, 3, 4), view, FzfListSettings.Default, FzfStylesMeasured.Dark256);

        Assert.AreEqual(current, row.IsCurrent);
    }

    [TestMethod]
    public void FrameRowOf_DefaultAndReverseLayouts_CountFromTheBottomAndTheTop()
    {
        FzfListView view = new([new FzfListItem("a")], 0);
        FzfListRow row = new(view.Items[0], 0, 0, new FzfListArea(2, 0, 3, 4), view, FzfListSettings.Default, FzfStylesMeasured.Dark256);

        Assert.AreEqual(4, row.FrameRowOf(0));
        Assert.AreEqual(2, (row with { Settings = FzfListSettings.Default with { Layout = Options.Typed.Sizes.FzfLayout.ReverseList } }).FrameRowOf(0));
    }
}
