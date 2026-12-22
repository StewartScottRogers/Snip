using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Output;

/// <summary>
/// FzfFrameWriter: the bytes of each kind of frame change, pinned on a small frame, and each replayed
/// through <see cref="AnsiScreen"/> to show the terminal ends up showing the frame.
/// </summary>
[TestClass]
public sealed partial class FzfFrameWriterTests
{
    private const string BeginFrame = "\u001b[?2026h\u001b[?7l\u001b[?25l";
    private const string EndFrame = "\u001b[?7h\u001b[?2026l";
    private const string ShowCursor = "\u001b[?25h";
    private const string ClearAlternateScreen = "\u001b[H\u001b[0m\u001b[J";
    private static readonly TerminalSize Small = new(4, 2);
    private static readonly CellStyle Bold = new(TerminalColour.Default, TerminalColour.Default, CellAttributes.Bold);

    [TestMethod]
    public void Render_FirstFrameOnTheAlternateScreen_ClearsAndDrawsItWhole()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);

        byte[] bytes = writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1));

        Assert.AreEqual(BeginFrame + ClearAlternateScreen + "ab\u001b[1B\rc" + ShowCursor + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "ab", "c"), screen.Frame);
        Assert.AreEqual((1, 1), (screen.CursorRow, screen.CursorColumn));
        Assert.IsTrue(screen.IsCursorVisible);
        Assert.IsTrue(screen.IsAutoWrapEnabled);
        Assert.IsFalse(screen.IsSynchronizedOutputActive);
    }

    [TestMethod]
    public void Render_OneCellChanged_DrawsOnlyThatCell()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));

        byte[] bytes = writer.Render(Frame(Small, "aX", "c"), new FrameCursor(1, 1));

        Assert.AreEqual(BeginFrame + "\u001b[1AX\u001b[1B\u001b[2G" + ShowCursor + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "aX", "c"), screen.Frame);
        Assert.AreEqual((1, 1), (screen.CursorRow, screen.CursorColumn));
    }

    [TestMethod]
    public void Render_OnlyTheStyleChanged_RedrawsTheCellInTheNewStyle()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));
        ScreenFrame bolder = Frame(Small, "ab", "c");
        bolder.Put(0, 1, new ScreenCell("b", 1, Bold));

        byte[] bytes = writer.Render(bolder, new FrameCursor(1, 1));

        Assert.AreEqual(BeginFrame + "\u001b[1A\u001b[0;1mb\u001b[1B\u001b[2G" + ShowCursor + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(bolder, screen.Frame);
    }

    [TestMethod]
    public void Render_NothingChanged_WritesOnlyTheFrameBrackets()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));

        byte[] bytes = writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1));

        Assert.AreEqual(BeginFrame + ShowCursor + EndFrame, Text(bytes));
    }

    [TestMethod]
    public void Cursor_IsWhereTheLastWriteLeftItAndTheOriginOnAnotherScreen()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        Assert.AreEqual(new FrameCursor(0, 0), writer.Cursor);

        writer.Render(Frame(Small, "ab", "c"), new FrameCursor(0, 1));
        Assert.AreEqual(new FrameCursor(0, 1), writer.Cursor);

        writer.Render(Frame(Small, "ab", "d"), cursorAfter: null);
        Assert.AreEqual(new FrameCursor(1, 1), writer.Cursor);

        writer.EnterAlternateScreen();
        Assert.AreEqual(new FrameCursor(0, 0), writer.Cursor);
    }

    [TestMethod]
    public void Render_NoCursor_LeavesTheCursorHidden()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);

        byte[] bytes = writer.Render(Frame(Small, "ab"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + ClearAlternateScreen + "ab" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.IsFalse(screen.IsCursorVisible);
    }

    [TestMethod]
    public void Render_WideCharacters_DrawTheGraphemeOnceForItsTwoCells()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        ScreenFrame wide = Frame(Small, string.Empty);
        wide.Put(0, 0, new ScreenCell("中", 2, CellStyle.Default));
        wide.Put(0, 2, new ScreenCell("a", 1, CellStyle.Default));

        byte[] bytes = writer.Render(wide, cursorAfter: null);

        Assert.AreEqual(BeginFrame + ClearAlternateScreen + "中a" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(wide, screen.Frame);
        Assert.AreEqual(ScreenCell.Continuation, screen.Frame[0, 1]);
    }

    [TestMethod]
    public void Render_WideCharacterReplacedByNarrowOnes_DrawsBothColumns()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        ScreenFrame wide = Frame(Small, string.Empty);
        wide.Put(0, 0, new ScreenCell("中", 2, CellStyle.Default));
        wide.Put(0, 2, new ScreenCell("a", 1, CellStyle.Default));
        screen.Write(writer.Render(wide, cursorAfter: null));

        byte[] bytes = writer.Render(Frame(Small, "xya"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\rxy" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "xya"), screen.Frame);
    }

    [TestMethod]
    public void Render_NarrowCharactersReplacedByAWideOne_DrawsTheWideGrapheme()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "xya"), cursorAfter: null));
        ScreenFrame wide = Frame(Small, "x");
        wide.Put(0, 1, new ScreenCell("日", 2, CellStyle.Default));

        byte[] bytes = writer.Render(wide, cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[2G日" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(wide, screen.Frame);
    }

    [TestMethod]
    public void Render_ShorterLine_ErasesToTheEndOfTheLineInTheDefaultStyle()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        ScreenFrame longer = Frame(Small, "a");
        longer.Put(0, 1, new ScreenCell("b", 1, Bold));
        screen.Write(writer.Render(longer, cursorAfter: null));

        byte[] bytes = writer.Render(Frame(Small, "a"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[2G\u001b[0m\u001b[K" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "a"), screen.Frame);
    }

    [TestMethod]
    public void Render_ShorterLineWithAChangeBeforeItsEnd_DrawsTheChangeThenErases()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "abcd"), cursorAfter: null));

        byte[] bytes = writer.Render(Frame(Small, "aX"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[2GX\u001b[K" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "aX"), screen.Frame);
    }

    [TestMethod]
    public void Render_TallerFrame_RedrawsItWhole()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(new TerminalSize(4, 3));
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));
        TerminalSize taller = new(4, 3);

        byte[] bytes = writer.Render(Frame(taller, "ab", "c", "d"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[H\u001b[Jab\u001b[1B\rc\u001b[1B\rd" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(taller, "ab", "c", "d"), screen.Frame);
    }

    [TestMethod]
    public void Render_ShorterFrame_RedrawsItWholeAndClearsTheRowsBelow()
    {
        TerminalSize tall = new(4, 3);
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(tall);
        screen.Write(writer.Render(Frame(tall, "ab", "c", "d"), cursorAfter: null));

        byte[] bytes = writer.Render(Frame(new TerminalSize(4, 1), "x"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[H\u001b[Jx" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(tall, "x"), screen.Frame);
    }

    [TestMethod]
    public void Render_Resized_RedrawsWholeOnTheResizedScreen()
    {
        (FzfFrameWriter writer, AnsiScreen _) = StartOnAlternateScreen(Small);
        _ = writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1));
        TerminalSize narrower = new(3, 2);
        AnsiScreen resized = new(narrower);
        resized.Write("\u001b[?1049hzzz\r\nzzz"u8);

        byte[] bytes = writer.Render(Frame(narrower, "abc", "d"), new FrameCursor(0, 2));

        Assert.AreEqual(BeginFrame + "\u001b[H\u001b[Jabc\u001b[1B\rd\u001b[1A\u001b[3G" + ShowCursor + EndFrame, Text(bytes));
        resized.Write(bytes);
        Assert.AreEqual(Frame(narrower, "abc", "d"), resized.Frame);
        Assert.AreEqual((0, 2), (resized.CursorRow, resized.CursorColumn));
    }

    [TestMethod]
    public void Invalidate_SameFrameAgain_RedrawsItWhole()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));
        screen.Write("\u001b[Hzz"u8);

        writer.Invalidate();
        byte[] bytes = writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1));

        Assert.AreEqual(BeginFrame + "\u001b[H\u001b[Jab\u001b[1B\rc" + ShowCursor + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "ab", "c"), screen.Frame);
    }

    [TestMethod]
    public void Render_FrameChangedAfterwards_DrawsAgainstTheCopyItKept()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        ScreenFrame frame = Frame(Small, "ab");
        screen.Write(writer.Render(frame, cursorAfter: null));
        frame.Put(0, 0, new ScreenCell("z", 1, CellStyle.Default));

        byte[] bytes = writer.Render(frame, cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\rz" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual(Frame(Small, "zb"), screen.Frame);
    }

    [TestMethod]
    public void Render_FirstFrameOnThePrimaryScreen_DrawsFromTheCursorsRow()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        AnsiScreen screen = new(new TerminalSize(4, 4));
        screen.Write("$\r\n\u001b[3G"u8);

        byte[] bytes = writer.Render(Frame(Small, "ab", "c"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\r\u001b[0m\u001b[Jab\u001b[1B\rc" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual("$   ", screen.Frame.RowText(0));
        Assert.AreEqual("ab  ", screen.Frame.RowText(1));
        Assert.AreEqual("c   ", screen.Frame.RowText(2));
    }

    [TestMethod]
    public void Render_PrimaryScreenFrameOfAnotherSize_MovesBackToItsFirstRowAndRedraws()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        AnsiScreen screen = new(new TerminalSize(4, 4));
        screen.Write("\u001b[1B"u8);
        screen.Write(writer.Render(Frame(Small, "ab", "c"), new FrameCursor(1, 1)));
        TerminalSize taller = new(4, 3);

        byte[] bytes = writer.Render(Frame(taller, "x", "y", "z"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\u001b[1A\r\u001b[Jx\u001b[1B\ry\u001b[1B\rz" + EndFrame, Text(bytes));
        screen.Write(bytes);
        Assert.AreEqual("    ", screen.Frame.RowText(0));
        Assert.AreEqual("x   ", screen.Frame.RowText(1));
        Assert.AreEqual("y   ", screen.Frame.RowText(2));
        Assert.AreEqual("z   ", screen.Frame.RowText(3));
    }

    [TestMethod]
    public void EnterAlternateScreen_Called_SwitchesScreens()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        AnsiScreen screen = new(Small);

        byte[] bytes = writer.EnterAlternateScreen();

        Assert.AreEqual("\u001b[?1049h", Text(bytes));
        Assert.IsTrue(writer.IsAlternateScreenActive);
        screen.Write(bytes);
        Assert.IsTrue(screen.IsAlternateScreenActive);
    }

    [TestMethod]
    public void LeaveAlternateScreen_AfterAFrame_ResetsTheStyleAndRestoresThePrimaryScreen()
    {
        (FzfFrameWriter writer, AnsiScreen screen) = StartOnAlternateScreen(Small);
        ScreenFrame bold = Frame(Small, string.Empty);
        bold.Put(0, 0, new ScreenCell("b", 1, Bold));
        screen.Write(writer.Render(bold, cursorAfter: null));

        byte[] bytes = writer.LeaveAlternateScreen();

        Assert.AreEqual("\u001b[0m\u001b[?1049l", Text(bytes));
        Assert.IsFalse(writer.IsAlternateScreenActive);
        screen.Write(bytes);
        Assert.IsFalse(screen.IsAlternateScreenActive);
        Assert.AreEqual(new ScreenFrame(Small), screen.Frame);
    }

    [TestMethod]
    public void Render_AfterLeavingTheAlternateScreen_RedrawsWholeFromTheCursorsRow()
    {
        (FzfFrameWriter writer, AnsiScreen _) = StartOnAlternateScreen(Small);
        _ = writer.Render(Frame(Small, "ab"), new FrameCursor(0, 2));
        _ = writer.LeaveAlternateScreen();

        byte[] bytes = writer.Render(Frame(Small, "ab"), cursorAfter: null);

        Assert.AreEqual(BeginFrame + "\r\u001b[0m\u001b[Jab" + EndFrame, Text(bytes));
    }

    [TestMethod]
    public async Task WriteFrameAsync_Frame_WritesTheRenderedBytesInOneWrite()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);
        FzfFrameWriter twin = new(TerminalColourDepth.TrueColour);
        ScriptedTerminal terminal = new(Small);

        await writer.WriteFrameAsync(terminal, Frame(Small, "ab"), new FrameCursor(0, 2), CancellationToken.None);

        Assert.HasCount(1, terminal.Writes);
        CollectionAssert.AreEqual(twin.Render(Frame(Small, "ab"), new FrameCursor(0, 2)), terminal.Writes[0].Bytes);
    }

    [TestMethod]
    public async Task WriteFrameAsync_NoTerminal_Throws()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await writer.WriteFrameAsync(null!, Frame(Small), null, CancellationToken.None));
    }

    [TestMethod]
    public void Render_NoFrame_Throws()
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.Render(null!, null));
    }

    [TestMethod]
    [DataRow(-1, 0)]
    [DataRow(2, 0)]
    [DataRow(0, -1)]
    [DataRow(0, 4)]
    public void Render_CursorOutsideTheFrame_Throws(int row, int column)
    {
        FzfFrameWriter writer = new(TerminalColourDepth.TrueColour);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => writer.Render(Frame(Small), new FrameCursor(row, column)));
    }

    [TestMethod]
    public void ColourDepth_Constructed_IsTheDepthGiven()
    {
        Assert.AreEqual(TerminalColourDepth.Basic16, new FzfFrameWriter(TerminalColourDepth.Basic16).ColourDepth);
    }

    private static (FzfFrameWriter Writer, AnsiScreen Screen) StartOnAlternateScreen(TerminalSize size, TerminalColourDepth depth = TerminalColourDepth.TrueColour)
    {
        FzfFrameWriter writer = new(depth);
        AnsiScreen screen = new(size);
        screen.Write(writer.EnterAlternateScreen());
        return (writer, screen);
    }

    /// <summary>A frame of plain text, one string per row from the top, each at most the frame's width.</summary>
    private static ScreenFrame Frame(TerminalSize size, params string[] rows)
    {
        ScreenFrame frame = new(size);
        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[row].Length; column++)
            {
                frame.Put(row, column, new ScreenCell(rows[row][column].ToString(), 1, CellStyle.Default));
            }
        }

        return frame;
    }

    private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);
}
