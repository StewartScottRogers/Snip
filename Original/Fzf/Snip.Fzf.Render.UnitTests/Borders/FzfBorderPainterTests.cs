using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Terminal.Model;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.Borders;

[TestClass]
public sealed class FzfBorderPainterTests
{
    private static readonly CellStyle BorderStyle = new(TerminalColour.FromAnsi(59), TerminalColour.Default, A.None);

    private static readonly CellStyle LabelStyle = new(TerminalColour.FromAnsi(145), TerminalColour.Default, A.Bold);

    private static readonly TerminalSize TenByFour = new(10, 4);

    private static readonly FzfRectangle WholeTenByFour = new(0, 0, 10, 4);

    [TestMethod]
    [DataRow(FzfBorderStyle.Rounded, "╭────────╮/│        │/│        │/╰────────╯")]
    [DataRow(FzfBorderStyle.Sharp, "┌────────┐/│        │/│        │/└────────┘")]
    [DataRow(FzfBorderStyle.Bold, "┏━━━━━━━━┓/┃        ┃/┃        ┃/┗━━━━━━━━┛")]
    [DataRow(FzfBorderStyle.Block, "▛▀▀▀▀▀▀▀▀▜/▌        ▐/▌        ▐/▙▄▄▄▄▄▄▄▄▟")]
    [DataRow(FzfBorderStyle.ThinBlock, "🭽▔▔▔▔▔▔▔▔🭾/▏        ▕/▏        ▕/🭼▁▁▁▁▁▁▁▁🭿")]
    [DataRow(FzfBorderStyle.Double, "╔════════╗/║        ║/║        ║/╚════════╝")]
    [DataRow(FzfBorderStyle.Dashed, "╭╶╶╶╶╶╶╶╶╮/┆        ┆/┆        ┆/╰╶╶╶╶╶╶╶╶╯")]
    [DataRow(FzfBorderStyle.Horizontal, "──────────/          /          /──────────")]
    [DataRow(FzfBorderStyle.Vertical, "│        │/│        │/│        │/│        │")]
    [DataRow(FzfBorderStyle.Top, "──────────/          /          /          ")]
    [DataRow(FzfBorderStyle.Bottom, "          /          /          /──────────")]
    [DataRow(FzfBorderStyle.Left, "│         /│         /│         /│         ")]
    [DataRow(FzfBorderStyle.Right, "         │/         │/         │/         │")]
    [DataRow(FzfBorderStyle.Line, "          /          /          /          ")]
    [DataRow(FzfBorderStyle.Inline, "          /          /          /          ")]
    [DataRow(FzfBorderStyle.None, "          /          /          /          ")]
    [DataRow(FzfBorderStyle.Undefined, "          /          /          /          ")]
    public void Paint_EachStyleAtTenByFour_DrawsFzfsCharacters(FzfBorderStyle style, string rows)
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(style, true, BorderStyle));

        Assert.AreEqual(rows.Replace('/', '\n'), frame.ToString());
    }

    [TestMethod]
    [DataRow(FzfBorderStyle.Rounded, 1, 2, 6, 2)]
    [DataRow(FzfBorderStyle.Horizontal, 1, 0, 10, 2)]
    [DataRow(FzfBorderStyle.Vertical, 0, 2, 6, 4)]
    [DataRow(FzfBorderStyle.Top, 1, 0, 10, 3)]
    [DataRow(FzfBorderStyle.Bottom, 0, 0, 10, 3)]
    [DataRow(FzfBorderStyle.Left, 0, 2, 8, 4)]
    [DataRow(FzfBorderStyle.Right, 0, 0, 8, 4)]
    [DataRow(FzfBorderStyle.Line, 0, 0, 10, 4)]
    [DataRow(FzfBorderStyle.None, 0, 0, 10, 4)]
    public void Paint_EachStyleAtTenByFour_ReturnsTheRectangleInside(FzfBorderStyle style, int top, int left, int width, int height)
    {
        ScreenFrame frame = new(TenByFour);

        FzfRectangle inner = FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(style, true, BorderStyle));

        Assert.AreEqual(new FzfRectangle(top, left, width, height), inner);
    }

    [TestMethod]
    public void Paint_NoUnicode_DrawsFzfsAsciiBox()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Double, false, BorderStyle));

        Assert.AreEqual("+--------+\n|        |\n|        |\n+--------+", frame.ToString());
    }

    [TestMethod]
    public void Paint_Box_DrawsSidesAndTheSpaceBesideThemInTheBorderStyle()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle));

        Assert.AreEqual(new ScreenCell("╭", 1, BorderStyle), frame[0, 0]);
        Assert.AreEqual(new ScreenCell(" ", 1, BorderStyle), frame[1, 1]);
        Assert.AreEqual(new ScreenCell(" ", 1, BorderStyle), frame[1, 8]);
        Assert.AreEqual(ScreenCell.Blank, frame[1, 5]);
    }

    [TestMethod]
    public void Paint_WindowInsideALargerFrame_DrawsOnlyWithinIt()
    {
        ScreenFrame frame = new(new TerminalSize(8, 5));

        FzfRectangle inner = FzfBorderPainter.Paint(frame, new FzfRectangle(1, 2, 5, 3), new FzfBorder(FzfBorderStyle.Sharp, true, BorderStyle));

        Assert.AreEqual("        \n  ┌───┐ \n  │   │ \n  └───┘ \n        ", frame.ToString());
        Assert.AreEqual(new FzfRectangle(2, 4, 1, 1), inner);
    }

    [TestMethod]
    public void Paint_OneRowBox_DrawsTheBottomLineOverTheTop()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FzfRectangle inner = FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 4, 1), new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle));

        Assert.AreEqual("╰──╯", frame.ToString());
        Assert.AreEqual(new FzfRectangle(1, 2, 0, 0), inner);
    }

    [TestMethod]
    public void Paint_NoRows_DrawsNothing()
    {
        ScreenFrame frame = new(TenByFour);

        FzfRectangle inner = FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 10, 0), new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("LBL", "0")));

        Assert.AreEqual(new ScreenFrame(TenByFour), frame);
        Assert.AreEqual(new FzfRectangle(1, 2, 6, 0), inner);
    }

    [TestMethod]
    public void Paint_WindowNarrowerThanItsCorners_DrawsTheCornersSideBySide()
    {
        ScreenFrame frame = new(new TerminalSize(3, 2));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 1, 2), new FzfBorder(FzfBorderStyle.Sharp, true, BorderStyle));

        Assert.AreEqual("┌┐ \n└┘ ", frame.ToString());
    }

    [TestMethod]
    [DataRow(null, "╭──LBL───╮")]
    [DataRow("center", "╭──LBL───╮")]
    [DataRow("3", "╭─LBL────╮")]
    [DataRow("-3", "╭────LBL─╮")]
    [DataRow("-1", "╭──────LBL")]
    [DataRow("1", "LBL──────╮")]
    [DataRow("50", "╭──────LBL")]
    [DataRow("-50", "LBL──────╮")]
    [DataRow("3:bottom:top", "╭─LBL────╮")]
    public void Paint_LabelOnTheTopLine_StartsWhereFzfPutsIt(string? position, string topRow)
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("LBL", position)));

        Assert.AreEqual(topRow, frame.RowText(0));
        Assert.AreEqual("╰────────╯", frame.RowText(3));
    }

    [TestMethod]
    [DataRow("bottom", "╰──LBL───╯")]
    [DataRow("2:bottom", "╰LBL─────╯")]
    [DataRow("-2,bottom", "╰─────LBL╯")]
    public void Paint_LabelOnTheBottomLine_StartsWhereFzfPutsIt(string position, string bottomRow)
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("LBL", position)));

        Assert.AreEqual("╭────────╮", frame.RowText(0));
        Assert.AreEqual(bottomRow, frame.RowText(3));
    }

    [TestMethod]
    public void Paint_Label_IsDrawnInTheLabelStyle()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("LBL", null)));

        Assert.AreEqual(new ScreenCell("L", 1, LabelStyle), frame[0, 3]);
        Assert.AreEqual(new ScreenCell("─", 1, BorderStyle), frame[0, 6]);
    }

    [TestMethod]
    [DataRow(FzfBorderStyle.Horizontal, null, 0, "───LBL────")]
    [DataRow(FzfBorderStyle.Top, null, 0, "───LBL────")]
    [DataRow(FzfBorderStyle.Bottom, null, 3, "───LBL────")]
    [DataRow(FzfBorderStyle.Bottom, "top", 3, "───LBL────")]
    [DataRow(FzfBorderStyle.Top, "bottom", 3, "   LBL    ")]
    [DataRow(FzfBorderStyle.Sharp, null, 0, "┌──LBL───┐")]
    public void Paint_LabelOnALineStyle_GoesOnTheLineFzfPicks(FzfBorderStyle style, string? position, int row, string text)
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(style, true, BorderStyle, Label("LBL", position)));

        Assert.AreEqual(text, frame.RowText(row));
    }

    [TestMethod]
    [DataRow(FzfBorderStyle.Vertical)]
    [DataRow(FzfBorderStyle.Left)]
    [DataRow(FzfBorderStyle.Right)]
    [DataRow(FzfBorderStyle.Line)]
    [DataRow(FzfBorderStyle.None)]
    public void Paint_LabelOnAStyleWithoutATopOrBottomLine_IsNotDrawn(FzfBorderStyle style)
    {
        ScreenFrame withLabel = new(TenByFour);
        ScreenFrame withoutLabel = new(TenByFour);

        FzfBorderPainter.Paint(withLabel, WholeTenByFour, new FzfBorder(style, true, BorderStyle, Label("LBL", null)));
        FzfBorderPainter.Paint(withoutLabel, WholeTenByFour, new FzfBorder(style, true, BorderStyle));

        Assert.AreEqual(withoutLabel, withLabel);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("\u0301")]
    [DataRow("\nsecond line")]
    public void Paint_LabelWithNothingToShowOnItsFirstLine_IsNotDrawn(string text)
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label(text, null)));

        Assert.AreEqual("╭────────╮", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelOfSeveralLines_DrawsItsFirstLine()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("AB\nCD", null)));

        Assert.AreEqual("╭───AB───╮", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelWiderThanTheBorder_IsCutAndEndsWithTheEllipsis()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("ABCDEFGHIJKL", null)));

        Assert.AreEqual("ABCDEFGH··", frame.RowText(0));
        Assert.AreEqual(new ScreenCell("·", 1, LabelStyle), frame[0, 9]);
    }

    [TestMethod]
    public void Paint_WideLabelWiderThanTheBorder_KeepsWholeWideCharacters()
    {
        ScreenFrame frame = new(new TerminalSize(9, 4));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 9, 4), new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("世界世界世界", null)));

        Assert.AreEqual("世界世··╮", frame.RowText(0));
        Assert.AreEqual(new ScreenCell("世", 2, LabelStyle), frame[0, 4]);
        Assert.AreEqual(ScreenCell.Continuation, frame[0, 5]);
    }

    [TestMethod]
    public void Paint_WideLabelThatFits_EndsAtItsColumnFromTheRight()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("世界", "-2")));

        Assert.AreEqual("╭────世界╮", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelWiderThanAOneColumnBorder_ShowsTheEllipsisCutToFit()
    {
        ScreenFrame frame = new(new TerminalSize(3, 3));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 1, 1, 3), new FzfBorder(FzfBorderStyle.Horizontal, true, BorderStyle, Label("ABC", null)));

        Assert.AreEqual(" · ", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelWiderThanTheBorderFromAColumnLeftOfTheScreen_OverwritesTheLastColumnAsFzfsTerminalDoes()
    {
        ScreenFrame frame = new(TenByFour);

        FzfBorderPainter.Paint(frame, WholeTenByFour, new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("ABCDEFGHIJKL", "5")));

        Assert.AreEqual("╭────────·", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelWiderThanTheBorderFromAColumnLeftOfTheScreenWithRoomRight_RunsOnFromTheBordersEdge()
    {
        ScreenFrame frame = new(new TerminalSize(12, 3));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 6, 3), new FzfBorder(FzfBorderStyle.Sharp, true, BorderStyle, Label("ABCDEFGH", "5")));

        Assert.AreEqual("┌────┐ABCD··", frame.RowText(0));
    }

    [TestMethod]
    public void Paint_LabelWiderThanTheBorderFromAColumnInsideTheMargin_StartsInTheMargin()
    {
        ScreenFrame frame = new(new TerminalSize(20, 4));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 4, 10, 4), new FzfBorder(FzfBorderStyle.Rounded, true, BorderStyle, Label("ABCDEFGHIJKL", "5")));

        Assert.AreEqual("  ABCDEFGH··─╮      ", frame.RowText(0));
    }

    private static FzfBorderLabel Label(string text, string? position) =>
        new(text, FzfLabelPosition.Parse(position), LabelStyle, FzfBorderLabel.DefaultEllipsis);
}
