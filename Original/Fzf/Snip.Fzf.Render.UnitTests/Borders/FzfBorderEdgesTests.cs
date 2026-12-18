using Snip.Fzf.Options.Typed.Border;

namespace Snip.Fzf.Render.Borders;

[TestClass]
public sealed class FzfBorderEdgesTests
{
    [TestMethod]
    [DataRow(FzfBorderStyle.Rounded, true, true, true, true)]
    [DataRow(FzfBorderStyle.Sharp, true, true, true, true)]
    [DataRow(FzfBorderStyle.Bold, true, true, true, true)]
    [DataRow(FzfBorderStyle.Block, true, true, true, true)]
    [DataRow(FzfBorderStyle.ThinBlock, true, true, true, true)]
    [DataRow(FzfBorderStyle.Double, true, true, true, true)]
    [DataRow(FzfBorderStyle.Dashed, true, true, true, true)]
    [DataRow(FzfBorderStyle.Horizontal, true, false, true, false)]
    [DataRow(FzfBorderStyle.Vertical, false, true, false, true)]
    [DataRow(FzfBorderStyle.Top, true, false, false, false)]
    [DataRow(FzfBorderStyle.Right, false, true, false, false)]
    [DataRow(FzfBorderStyle.Bottom, false, false, true, false)]
    [DataRow(FzfBorderStyle.Left, false, false, false, true)]
    [DataRow(FzfBorderStyle.Line, false, false, false, false)]
    [DataRow(FzfBorderStyle.Inline, false, false, false, false)]
    [DataRow(FzfBorderStyle.None, false, false, false, false)]
    [DataRow(FzfBorderStyle.Undefined, false, false, false, false)]
    public void Sides_EachStyle_AreFzfsBorderShapeSides(FzfBorderStyle style, bool top, bool right, bool bottom, bool left)
    {
        bool[] sides = [style.HasTop(), style.HasRight(), style.HasBottom(), style.HasLeft()];

        CollectionAssert.AreEqual(new[] { top, right, bottom, left }, sides);
        Assert.AreEqual(top || bottom, style.CarriesLabel());
        Assert.AreEqual(new FzfEdges(top ? 1 : 0, right ? 2 : 0, bottom ? 1 : 0, left ? 2 : 0), style.Thickness());
    }

    [TestMethod]
    public void Inner_WindowSmallerThanTheSides_IsNeverNegative()
    {
        FzfRectangle inner = FzfBorderStyle.Rounded.Inner(new FzfRectangle(5, 5, 3, 1));

        Assert.AreEqual(new FzfRectangle(6, 7, 0, 0), inner);
    }
}
