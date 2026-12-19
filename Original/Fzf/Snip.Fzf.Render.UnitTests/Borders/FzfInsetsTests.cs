using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Margins and paddings on a 30-column, 12-row screen. The rectangles are the ones fzf 0.76.0 drew on that screen
/// with the same options (measured 2026-12-18, see <see cref="FzfBorderCaptures"/> for how).
/// </summary>
[TestClass]
public sealed class FzfInsetsTests
{
    private static readonly TerminalSize Screen = new(30, 12);

    [TestMethod]
    [DataRow("--margin=1", 1, 1, 28, 10, 2, 3, 24, 8)]
    [DataRow("--margin=1,3", 1, 3, 24, 10, 2, 5, 20, 8)]
    [DataRow("--margin=1,2,3", 1, 2, 26, 8, 2, 4, 22, 6)]
    [DataRow("--margin=1,2,3,4", 1, 4, 24, 8, 2, 6, 20, 6)]
    [DataRow("--margin=0", 0, 0, 30, 12, 1, 2, 26, 10)]
    public void From_MarginInOneToFourValues_PlacesBorderAndContentAsFzf(string margin, int top, int left, int width, int height, int contentTop, int contentLeft, int contentWidth, int contentHeight)
    {
        FzfInsets insets = InsetsOf("--border", margin);

        Assert.AreEqual(new FzfRectangle(top, left, width, height), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(contentTop, contentLeft, contentWidth, contentHeight), insets.ContentRectangle);
    }

    [TestMethod]
    [DataRow("--padding=1", 2, 3, 24, 8)]
    [DataRow("--padding=1,2", 2, 4, 22, 8)]
    [DataRow("--padding=1,2,3", 2, 4, 22, 6)]
    [DataRow("--padding=1,2,0,3", 2, 5, 21, 9)]
    public void From_PaddingInOneToFourValues_PlacesContentInsideTheBorder(string padding, int top, int left, int width, int height)
    {
        FzfInsets insets = InsetsOf("--border", padding);

        Assert.AreEqual(new FzfRectangle(0, 0, 30, 12), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(top, left, width, height), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_MarginAndPadding_AddsTheBordersSidesToTheMargin()
    {
        FzfInsets insets = InsetsOf("--border", "--margin=1,2,3,4", "--padding=1,2,0,3");

        Assert.AreEqual(new FzfEdges(2, 4, 4, 6), insets.MarginWithBorder);
        Assert.AreEqual(new FzfEdges(1, 2, 0, 3), insets.Padding);
        Assert.AreEqual(new FzfRectangle(1, 4, 24, 8), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(3, 9, 15, 5), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_PercentMarginAndPadding_TakesTheShareOfHeightOrWidthRoundedDown()
    {
        FzfInsets insets = InsetsOf("--margin=10%,15%", "--padding=5%,10%");

        Assert.AreEqual(new FzfEdges(1, 4, 1, 4), insets.MarginWithBorder);
        Assert.AreEqual(new FzfEdges(0, 3, 0, 3), insets.Padding);
        Assert.AreEqual(new FzfRectangle(1, 7, 16, 10), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_PercentLeavingTooFewLines_ShrinksMarginAndPaddingInProportion()
    {
        FzfInsets insets = InsetsOf("--border", "--margin=10%,15%", "--padding=25%");

        Assert.AreEqual(new FzfEdges(1, 6, 1, 6), insets.MarginWithBorder);
        Assert.AreEqual(new FzfEdges(2, 7, 2, 7), insets.Padding);
        Assert.AreEqual(new FzfRectangle(0, 4, 22, 12), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(3, 13, 4, 6), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_MarginLeavingTooFewColumnsAndLines_ShrinksBothWaysKeepingTheBorder()
    {
        FzfInsets insets = InsetsOf("--border", "--margin=8,20", "--padding=2");

        Assert.AreEqual(new FzfEdges(3, 11, 3, 11), insets.MarginWithBorder);
        Assert.AreEqual(new FzfEdges(0, 1, 0, 1), insets.Padding);
        Assert.AreEqual(new FzfRectangle(2, 9, 12, 8), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(3, 12, 6, 6), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_MarginShrunkBelowTheBorder_KeepsTheBordersOwnSide()
    {
        FzfInsets insets = FzfInsets.From(new TerminalSize(10, 3), FzfBorderStyle.Rounded, Sides(5), FzfSides.None);

        Assert.AreEqual(new FzfEdges(1, 3, 1, 3), insets.MarginWithBorder);
        Assert.AreEqual(new FzfRectangle(1, 3, 4, 1), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_ScreenSmallerThanTheMinimum_KeepsTheWholeScreen()
    {
        FzfInsets insets = FzfInsets.From(new TerminalSize(2, 2), FzfBorderStyle.None, Sides(1), FzfSides.None);

        Assert.AreEqual(new FzfEdges(0, 0, 0, 0), insets.MarginWithBorder);
        Assert.AreEqual(new FzfRectangle(0, 0, 2, 2), insets.ContentRectangle);
    }

    [TestMethod]
    public void From_LargerMinimum_ShrinksSooner()
    {
        FzfInsets insets = FzfInsets.From(Screen, FzfBorderStyle.None, Sides(2), FzfSides.None, minimumWidth: 28, minimumHeight: 10);

        Assert.AreEqual(new FzfEdges(1, 1, 1, 1), insets.MarginWithBorder);
    }

    [TestMethod]
    [DataRow(FzfBorderStyle.Horizontal, 2, 1, 2, 1, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Vertical, 1, 3, 1, 3, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Top, 2, 1, 1, 1, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Right, 1, 3, 1, 1, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Bottom, 1, 1, 2, 1, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Left, 1, 1, 1, 3, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Line, 1, 1, 1, 1, 1, 1, 28, 10)]
    [DataRow(FzfBorderStyle.Undefined, 1, 1, 1, 1, 1, 1, 28, 10)]
    public void From_EachBorderStyle_AddsOnlyTheSidesItDraws(FzfBorderStyle style, int top, int right, int bottom, int left, int borderTop, int borderLeft, int borderWidth, int borderHeight)
    {
        FzfInsets insets = FzfInsets.From(Screen, style, Sides(1), FzfSides.None);

        Assert.AreEqual(new FzfEdges(top, right, bottom, left), insets.MarginWithBorder);
        Assert.AreEqual(new FzfRectangle(borderTop, borderLeft, borderWidth, borderHeight), insets.BorderRectangle);
    }

    [TestMethod]
    public void BorderRectangle_ScreenWithNoRoom_IsNeverNegative()
    {
        FzfInsets insets = new(new TerminalSize(2, 2), FzfBorderStyle.None, new FzfEdges(3, 3, 3, 3), new FzfEdges(1, 1, 1, 1));

        Assert.AreEqual(new FzfRectangle(3, 3, 0, 0), insets.BorderRectangle);
        Assert.AreEqual(new FzfRectangle(4, 4, 0, 0), insets.ContentRectangle);
    }

    private static FzfSides Sides(double size) => new(FzfSize.Fixed(size), FzfSize.Fixed(size), FzfSize.Fixed(size), FzfSize.Fixed(size));

    private static FzfInsets InsetsOf(params string[] arguments)
    {
        Snip.Fzf.Options.FzfOptions options = OptionsOf(arguments);
        FzfSizes sizes = FzfSizes.From(options);
        return FzfInsets.From(Screen, FzfBorderStyles.From(options, FzfBorderStyles.UnixDefault).Border, sizes.Margin, sizes.Padding);
    }
}
