using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// The footer of <see cref="FzfFooterPainter"/>. Rows measured on 2026-12-21 on the screens of the pinned fzf 0.76.0
/// (linux_amd64), as <see cref="FzfSectionCaptures"/> says.
/// </summary>
[TestClass]
public sealed class FzfFooterPainterTests
{
    [TestMethod]
    [DataRow("default", "  F1|  F2|──────────||||  0/0 ───|>")]
    [DataRow("reverse", ">|  0/0 ───||||──────────|  F1|  F2")]
    [DataRow("reverse-list", "  F1|  F2|──────────||||  0/0 ───|>")]
    public void Paint_EachLayout_ReadsDownwardsPastTheList(string layout, string expected)
    {
        string[] rows = new SectionPainting(10, 8, "--layout=" + layout, "--footer=F1\nF2").PaintRows();

        Assert.AreEqual(expected, string.Join('|', rows));
    }

    [TestMethod]
    public void Paint_MoreLinesThanRows_KeepsTheFirst()
    {
        string[] rows = new SectionPainting(10, 6, "--footer=1\n2\n3\n4\n5\n6\n7").PaintRows();

        CollectionAssert.AreEqual(new[] { "  1", "  2", "  3" }, rows[..3]);
    }

    [TestMethod]
    public void Paint_ColourLeftOnAtALineEnd_CarriesOnIntoTheNext()
    {
        ScreenFrame frame = new SectionPainting(10, 8, "--footer=\u001b[7mrev\nstill").Paint().Frame;

        Assert.AreEqual(CellAttributes.Reverse, frame[0, 2].Style.Attributes);
        Assert.AreEqual(CellAttributes.Reverse, frame[1, 2].Style.Attributes);
    }

    [TestMethod]
    public void Paint_NoFooter_DrawsNothing()
    {
        ScreenFrame frame = new SectionPainting(10, 8, "--no-input").Paint().Frame;

        Assert.AreEqual(new ScreenFrame(frame.Size), frame);
    }
}
