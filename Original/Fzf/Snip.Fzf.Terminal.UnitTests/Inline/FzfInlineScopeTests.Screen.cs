using System.Text;
using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Output;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>FzfInlineScope replayed through AnsiScreen with a frame from FzfFrameWriter between start and end.</summary>
public sealed partial class FzfInlineScopeTests
{
    private static readonly string Blank = new(' ', 40);

    [TestMethod]
    [DataRow(3, 3, 0)]
    [DataRow(5, 5, 0)]
    [DataRow(8, 5, 3)]
    [DataRow(9, 5, 4)]
    public async Task StartAsync_ReplayedOnAScreen_KeepsTheEarlierTextAndBlanksTheReservedLines(int cursorRow, int areaTop, int scrolled)
    {
        AnsiScreen screen = ScreenWithLinesAbove(cursorRow);
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(cursorRow, 0), new FzfCursorPositionEvent(cursorRow, 0), new FzfCursorPositionEvent(areaTop, 0));

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);
        screen.Write(terminal.WrittenBytes());

        Assert.AreEqual(areaTop, scope.AreaTopRow);
        Assert.AreEqual(areaTop, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
        AssertEarlierLines(screen, cursorRow, scrolled);
        AssertBlank(screen, areaTop, areaTop + 5);
        Assert.IsFalse(screen.IsSynchronizedOutputActive);
        Assert.IsTrue(screen.IsCursorVisible);
    }

    [TestMethod]
    [DataRow(3, 3, 0)]
    [DataRow(9, 5, 4)]
    public async Task EndAsync_ReplayedAfterAFrame_BlanksExactlyTheReservedLinesAndLeavesTheCursorOnTheFirst(int cursorRow, int areaTop, int scrolled)
    {
        AnsiScreen screen = ScreenWithLinesAbove(cursorRow);
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(cursorRow, 0), new FzfCursorPositionEvent(cursorRow, 0), new FzfCursorPositionEvent(areaTop, 0));
        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);
        screen.Write(terminal.WrittenBytes());
        int written = terminal.Writes.Count;
        FzfFrameWriter writer = new(TerminalColourDepth.None);
        await writer.WriteFrameAsync(terminal, FinderFrame(), new FrameCursor(4, 2), CancellationToken.None);
        screen.Write(terminal.Writes[written].Bytes);
        string[] duringRun = [.. Enumerable.Range(areaTop, 5).Select(screen.Frame.RowText)];

        await scope.EndAsync(4, CancellationToken.None);
        screen.Write(terminal.Writes[written + 1].Bytes);

        CollectionAssert.AreEqual(new[] { "  a", "  b", "  c", "  3/3", "> " }.Select(text => text.PadRight(40)).ToArray(), duringRun);
        AssertEarlierLines(screen, cursorRow, scrolled);
        AssertBlank(screen, areaTop, 10);
        Assert.AreEqual(areaTop, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
    }

    [TestMethod]
    public async Task EndAsync_CursorAfterTextReplayed_ReturnsToTheEndOfTheText()
    {
        AnsiScreen screen = ScreenWithLinesAbove(3);
        screen.Write("$ fzf"u8);
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5), new FzfCursorPositionEvent(3, 5), new FzfCursorPositionEvent(3, 5));
        screen.Write(terminal.WrittenBytes());
        int afterStartRow = screen.CursorRow;
        int written = terminal.Writes.Count;

        await scope.EndAsync(0, CancellationToken.None);
        screen.Write(terminal.Writes[written].Bytes);

        Assert.AreEqual(4, afterStartRow);
        Assert.AreEqual("$ fzf".PadRight(40), screen.Frame.RowText(3));
        AssertBlank(screen, 4, 10);
        Assert.AreEqual(3, screen.CursorRow);
        Assert.AreEqual(5, screen.CursorColumn);
    }

    [TestMethod]
    public async Task EndAsync_NoClearReplayed_LeavesTheFrameAndRestoresTheCursorToTheFirstLine()
    {
        AnsiScreen screen = ScreenWithLinesAbove(3);
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5, ClearOnExit: false), new ManualTimerClock(), CancellationToken.None);
        FzfFrameWriter writer = new(TerminalColourDepth.None);
        await writer.WriteFrameAsync(terminal, FinderFrame(), new FrameCursor(4, 2), CancellationToken.None);

        await scope.EndAsync(4, CancellationToken.None);
        screen.Write(terminal.WrittenBytes());

        AssertEarlierLines(screen, 3, 0);
        Assert.AreEqual("  a".PadRight(40), screen.Frame.RowText(3));
        Assert.AreEqual("> ".PadRight(40), screen.Frame.RowText(7));
        Assert.AreEqual(3, screen.CursorRow);
        Assert.AreEqual(0, screen.CursorColumn);
    }

    private static AnsiScreen ScreenWithLinesAbove(int cursorRow)
    {
        AnsiScreen screen = new(TenByForty);
        StringBuilder text = new();
        for (int row = 0; row < cursorRow; row++)
        {
            text.Append("line ").Append(row).Append("\r\n");
        }

        return Replay(screen, Encoding.UTF8.GetBytes(text.ToString()));
    }

    private static ScreenFrame FinderFrame()
    {
        ScreenFrame frame = new(new TerminalSize(40, 5));
        string[] rows = ["  a", "  b", "  c", "  3/3", "> "];
        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[row].Length; column++)
            {
                frame.Put(row, column, new ScreenCell(rows[row][column].ToString(), 1, CellStyle.Default));
            }
        }

        return frame;
    }

    private static void AssertEarlierLines(AnsiScreen screen, int cursorRow, int scrolled)
    {
        for (int line = scrolled; line < cursorRow; line++)
        {
            Assert.AreEqual($"line {line}".PadRight(40), screen.Frame.RowText(line - scrolled), $"line {line}");
        }
    }

    private static void AssertBlank(AnsiScreen screen, int fromRow, int toRow)
    {
        for (int row = fromRow; row < toRow; row++)
        {
            Assert.AreEqual(Blank, screen.Frame.RowText(row), $"row {row}");
        }
    }
}
