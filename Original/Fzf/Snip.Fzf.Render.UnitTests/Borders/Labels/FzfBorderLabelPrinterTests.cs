using Snip.Fzf.Render.Preview;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders.Labels;

/// <summary><see cref="FzfBorderLabelPrinter"/> on its own, and the painters that hand it a section's label.</summary>
[TestClass]
public sealed class FzfBorderLabelPrinterTests
{
    private static readonly CellStyle LabelStyle = new(TerminalColour.FromAnsi(145), TerminalColour.FromAnsi(17), CellAttributes.Underline);

    private static readonly CellStyle RedOverLabel = LabelStyle with { Foreground = TerminalColour.FromAnsi(1) };

    [TestMethod]
    public void Print_ColouredLabel_DrawsItsColoursOverTheLabelStyle()
    {
        ScreenFrame frame = Printed(Label("\u001b[31mAB\u001b[0mC"), 0, 6);

        Assert.AreEqual("ABC   ", frame.RowText(0));
        Assert.AreEqual(RedOverLabel, frame[0, 1].Style);
        Assert.AreEqual(LabelStyle, frame[0, 2].Style);
        Assert.AreEqual(ScreenCell.Blank, frame[0, 3]);
    }

    [TestMethod]
    public void Print_ColourOff_KeepsOnlyTheLabelsAttributes()
    {
        ScreenFrame frame = Printed(Label("\u001b[1;31mA") with { Colored = false }, 0, 6);

        Assert.AreEqual(LabelStyle with { Attributes = CellAttributes.Underline | CellAttributes.Bold }, frame[0, 0].Style);
    }

    [TestMethod]
    public void Print_Tab_ReachesTheNextTabStopFromTheLabelsStart()
    {
        FzfBorderLabel label = Label("A\tB") with { Tabstop = 4 };

        ScreenFrame frame = Printed(label, 2, 8);

        Assert.AreEqual("  A   B ", frame.RowText(0));
        Assert.AreEqual(new ScreenCell(" ", 1, LabelStyle), frame[0, 4]);
        Assert.AreEqual(5, new FzfBorderLabelPrinter(label).Width);
    }

    [TestMethod]
    [DataRow("\u001b[31mABCDEFGH", "ABCDEF")]
    [DataRow("A\tB", "A     ")]
    [DataRow("\u001b[31m世界世界", "世界世")]
    [DataRow("ABCDEFGH", "ABCD··")]
    public void Print_WiderThanItsLimit_EndsWithTheEllipsisOnlyWithoutColoursAndTabs(string text, string shown)
    {
        ScreenFrame frame = new(new TerminalSize(6, 1));

        new FzfBorderLabelPrinter(Label(text) with { Tabstop = 6 }).Print(frame, 0, 0, 6);

        Assert.AreEqual(shown, frame.RowText(0));
    }

    [TestMethod]
    public void Print_NoColumns_DrawsNothing()
    {
        ScreenFrame frame = new(new TerminalSize(3, 1));

        new FzfBorderLabelPrinter(Label("\u001b[31mABC")).Print(frame, 0, 0, 0);

        Assert.AreEqual("   ", frame.RowText(0));
    }

    [TestMethod]
    public void Print_WideGraphemesPastTheScreensEdge_AreDrawnWhereTheyFit()
    {
        ScreenFrame frame = Printed(Label("\u001b[31m世界"), 1, 4);

        Assert.AreEqual(" 世 ", frame.RowText(0));
        Assert.AreEqual(new ScreenCell("世", 2, RedOverLabel), frame[0, 1]);
    }

    [TestMethod]
    public void SectionBorderPainter_LabelWithATab_UsesTheListsTabstop()
    {
        SectionPainting painting = new(30, 12, "--tabstop=4", "--input-border", "--input-label=A\tB", "--input-label-pos=3");

        Assert.IsTrue(painting.PaintRows().Any(row => row.Contains("─A   B─", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void SectionBorderPainter_NoColor_DrawsNoLabelColour()
    {
        SectionPainting painting = new(30, 12, "--no-color", "--input-border", "--input-label=\u001b[1;31mQ");

        CellStyle style = StyleOf(painting.Paint().Frame, "Q");

        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold), style);
    }

    [TestMethod]
    public void PreviewPainter_LabelWithATab_UsesThePreviewsTabstop()
    {
        PreviewPainting painting = new(8, "--tabstop=4", "--preview-label=A\tB", "--preview-label-pos=3");

        painting.Paint("text\n");

        Assert.IsTrue(painting.Rows()[0].Contains("─A   B─", StringComparison.Ordinal), painting.Rows()[0]);
    }

    [TestMethod]
    public void PreviewPainter_NoColor_DrawsNoLabelColour()
    {
        PreviewPainting painting = new(8, "--no-color", "--preview-label=\u001b[1;31mQ");

        painting.Paint("text\n");

        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold), StyleOf(painting.Frame, "Q"));
    }

    private static ScreenFrame Printed(FzfBorderLabel label, int column, int columns)
    {
        ScreenFrame frame = new(new TerminalSize(columns, 1));
        new FzfBorderLabelPrinter(label).Print(frame, 0, column, 20);
        return frame;
    }

    private static CellStyle StyleOf(ScreenFrame frame, string grapheme) => Enumerable.Range(0, frame.Size.Rows)
        .SelectMany(row => Enumerable.Range(0, frame.Size.Columns).Select(column => frame[row, column]))
        .Single(cell => cell.Grapheme == grapheme)
        .Style;

    private static FzfBorderLabel Label(string text) => new(text, FzfLabelPosition.Parse(null), LabelStyle, FzfBorderLabel.DefaultEllipsis);
}
