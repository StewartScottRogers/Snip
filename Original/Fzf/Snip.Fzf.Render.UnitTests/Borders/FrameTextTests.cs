using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

[TestClass]
public sealed class FrameTextTests
{
    private static readonly CellStyle Style = new(TerminalColour.FromAnsi(1), TerminalColour.Default, CellAttributes.None);

    [TestMethod]
    public void Print_TextThatFits_PutsEachGraphemeInStyle()
    {
        ScreenFrame frame = new(new TerminalSize(6, 1));

        FrameText.Print(frame, 0, 1, "a世b", Style);

        Assert.AreEqual(" a世b ", frame.RowText(0));
        Assert.AreEqual(new ScreenCell("世", 2, Style), frame[0, 2]);
    }

    [TestMethod]
    public void Print_PastTheLastColumn_OverwritesTheLastColumn()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FrameText.Print(frame, 0, 2, "abcd", Style);

        Assert.AreEqual("  ad", frame.RowText(0));
    }

    [TestMethod]
    public void Print_WideGraphemeOnTheLastColumn_IsDropped()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FrameText.Print(frame, 0, 3, "世x", Style);

        Assert.AreEqual("   x", frame.RowText(0));
    }

    [TestMethod]
    public void Print_FromLeftOfTheFrame_DrawsOnlyWhatFallsInside()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FrameText.Print(frame, 0, -2, "abcd", Style);

        Assert.AreEqual("cd  ", frame.RowText(0));
    }

    [TestMethod]
    public void Print_GraphemeTakingNoColumns_IsSkipped()
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FrameText.Print(frame, 0, 0, "a\u0007b", Style);

        Assert.AreEqual("ab  ", frame.RowText(0));
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(1)]
    public void Print_RowOutsideTheFrame_DrawsNothing(int row)
    {
        ScreenFrame frame = new(new TerminalSize(4, 1));

        FrameText.Print(frame, row, 0, "abcd", Style);

        Assert.AreEqual(new ScreenFrame(new TerminalSize(4, 1)), frame);
    }
}
