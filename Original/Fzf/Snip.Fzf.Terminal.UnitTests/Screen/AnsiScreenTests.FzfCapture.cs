using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Screen;

/// <summary>AnsiScreen replaying fzf 0.76.0's own bytes (<see cref="FzfCapturedOutput"/>).</summary>
public sealed partial class AnsiScreenTests
{
    private static readonly string Blank40 = new(' ', 40);
    private static readonly CellStyle Bold = new(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold);
    private static readonly CellStyle BoldReverse = Bold with { Attributes = CellAttributes.Bold | CellAttributes.Reverse };
    private static readonly CellStyle BoldUnderlineReverse = Bold with { Attributes = CellAttributes.Bold | CellAttributes.Underline | CellAttributes.Reverse };
    private static readonly CellStyle Dim = new(TerminalColour.Default, TerminalColour.Default, CellAttributes.Dim);

    [TestMethod]
    public void Write_FzfThreeLineExample_CaptureIsTheRecordedLength()
    {
        Assert.AreEqual(1801, FzfCapturedOutput.ThreeLineExampleNoColour.Length);
        Assert.AreEqual(2034, FzfCapturedOutput.ThreeLineExampleColour.Length);
    }

    [TestMethod]
    public void Write_FzfThreeLineExampleNoColour_AlternateScreenShowsTheLastFrame()
    {
        AnsiScreen screen = ReplayUntilAlternateScreenIsLeft(FzfCapturedOutput.ThreeLineExampleNoColour);

        ScreenFrame frame = screen.AlternateFrame;
        for (int row = 0; row < 7; row++)
        {
            Assert.AreEqual(Blank40, frame.RowText(row), $"row {row}");
        }

        Assert.AreEqual("▌ src/main.rs".PadRight(40), frame.RowText(7));
        Assert.AreEqual("  1/3 " + new string('─', 33) + " ", frame.RowText(8));
        Assert.AreEqual("> ma".PadRight(40), frame.RowText(9));
        Assert.AreEqual(9, screen.CursorRow);
        Assert.AreEqual(4, screen.CursorColumn);
        Assert.IsTrue(screen.IsCursorVisible);
        Assert.IsTrue(screen.IsAutoWrapEnabled);
        Assert.IsFalse(screen.IsSynchronizedOutputActive);
    }

    [TestMethod]
    public void Write_FzfThreeLineExampleNoColour_AlternateScreenKeepsFzfsAttributes()
    {
        AnsiScreen screen = ReplayUntilAlternateScreenIsLeft(FzfCapturedOutput.ThreeLineExampleNoColour);

        ScreenFrame frame = screen.AlternateFrame;
        Assert.AreEqual(Bold, frame[7, 0].Style);
        Assert.AreEqual(CellStyle.Default, frame[7, 1].Style);
        Assert.AreEqual(BoldReverse, frame[7, 2].Style);
        Assert.AreEqual(BoldUnderlineReverse, frame[7, 6].Style);
        Assert.AreEqual(BoldUnderlineReverse, frame[7, 7].Style);
        Assert.AreEqual(BoldReverse, frame[7, 12].Style);
        Assert.AreEqual(CellStyle.Default, frame[7, 13].Style);
        Assert.AreEqual(CellStyle.Default, frame[8, 4].Style);
        Assert.AreEqual(Dim, frame[8, 5].Style);
        Assert.AreEqual(Dim, frame[8, 38].Style);
        Assert.AreEqual(CellStyle.Default, frame[8, 39].Style);
        Assert.AreEqual(Bold, frame[9, 0].Style);
        Assert.AreEqual(CellStyle.Default, frame[9, 1].Style);
        Assert.AreEqual(Bold, frame[9, 2].Style);
        Assert.AreEqual(Bold, frame[9, 3].Style);
    }

    [TestMethod]
    public void Write_FzfThreeLineExampleNoColour_PrimaryScreenHoldsTheSelection()
    {
        AnsiScreen screen = new(new TerminalSize(FzfCapturedOutput.Columns, FzfCapturedOutput.Rows));

        screen.Write(FzfCapturedOutput.ThreeLineExampleNoColour);

        Assert.IsFalse(screen.IsAlternateScreenActive);
        Assert.AreSame(screen.PrimaryFrame, screen.Frame);
        Assert.AreEqual("src/main.rs".PadRight(40), screen.Frame.RowText(0));
        for (int row = 1; row < 10; row++)
        {
            Assert.AreEqual(Blank40, screen.Frame.RowText(row), $"row {row}");
        }

        Assert.AreEqual(1, screen.CursorRow);
        Assert.AreEqual(11, screen.CursorColumn);
    }

    [TestMethod]
    public void Write_FzfThreeLineExampleColour_AlternateScreenKeepsTheThemesColours()
    {
        AnsiScreen screen = ReplayUntilAlternateScreenIsLeft(FzfCapturedOutput.ThreeLineExampleColour);

        ScreenFrame frame = screen.AlternateFrame;
        TerminalColour background = TerminalColour.FromAnsi(236);
        Assert.AreEqual("▌ src/main.rs".PadRight(40), frame.RowText(7));
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(161), background, CellAttributes.Bold), frame[7, 0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Default, background, CellAttributes.None), frame[7, 1].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(254), background, CellAttributes.Bold), frame[7, 2].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(151), background, CellAttributes.Bold), frame[7, 6].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(144), TerminalColour.Default, CellAttributes.None), frame[8, 2].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(59), TerminalColour.Default, CellAttributes.None), frame[8, 6].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(110), TerminalColour.Default, CellAttributes.Bold), frame[9, 0].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.FromAnsi(110), TerminalColour.Default, CellAttributes.None), frame[9, 1].Style);
        Assert.AreEqual(Bold, frame[9, 2].Style);
        Assert.AreEqual(Blank40, frame.RowText(6));
        Assert.AreEqual(ScreenCell.Blank, frame[5, 0]);
    }

    [TestMethod]
    public void Write_FzfThreeLineExampleColour_PrimaryScreenHoldsTheSelection()
    {
        AnsiScreen screen = new(new TerminalSize(FzfCapturedOutput.Columns, FzfCapturedOutput.Rows));

        screen.Write(FzfCapturedOutput.ThreeLineExampleColour);

        Assert.AreEqual("src/main.rs".PadRight(40), screen.PrimaryFrame.RowText(0));
        Assert.AreEqual(CellStyle.Default, screen.PrimaryFrame[0, 0].Style);
    }

    [TestMethod]
    public void Write_FzfCaptureOneByteAtATime_EndsOnTheSameScreens()
    {
        AnsiScreen whole = new(new TerminalSize(FzfCapturedOutput.Columns, FzfCapturedOutput.Rows));
        AnsiScreen bytewise = new(new TerminalSize(FzfCapturedOutput.Columns, FzfCapturedOutput.Rows));
        byte[] capture = FzfCapturedOutput.ThreeLineExampleColour.ToArray();

        whole.Write(capture);
        foreach (byte value in capture)
        {
            bytewise.Write([value]);
        }

        Assert.AreEqual(whole.PrimaryFrame, bytewise.PrimaryFrame);
        Assert.AreEqual(whole.AlternateFrame, bytewise.AlternateFrame);
    }

    private static AnsiScreen ReplayUntilAlternateScreenIsLeft(ReadOnlySpan<byte> capture)
    {
        AnsiScreen screen = new(new TerminalSize(FzfCapturedOutput.Columns, FzfCapturedOutput.Rows));
        int leave = capture.IndexOf("\e[?1049l"u8);
        screen.Write(capture[..leave]);
        Assert.IsTrue(screen.IsAlternateScreenActive);
        return screen;
    }
}
