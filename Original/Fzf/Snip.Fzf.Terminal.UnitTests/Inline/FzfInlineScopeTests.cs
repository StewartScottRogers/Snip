using System.Text;
using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>
/// FzfInlineScope's bytes, pinned from fzf 0.76.0 (fzf-0.76.0-linux_amd64, WSL Ubuntu) measured on 2026-12-18 on
/// a 10-row, 40-column pseudo-terminal: <c>(sleep 0.2; printf "$reply"; sleep 1; printf '\r') | script -q -e -c
/// "stty rows 10 cols 40 -onlcr; TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf --no-color --height 5 &lt; in.txt"
/// /dev/null</c>, with the reply <c>ESC[4;1R</c> twice (or none, or <c>ESC[4;6R</c> twice, or <c>ESC[4;1R ESC[4;2R</c>).
/// fzf queues its setup with the first frame in one synchronized update; the scope closes its own update there,
/// which leaves the same screen.
/// </summary>
[TestClass]
public sealed partial class FzfInlineScopeTests
{
    private const string Begin = "\u001b[?2026h\u001b[?7l\u001b[?25l";
    private const string End = "\u001b[?25h\u001b[?7h\u001b[?2026l";
    private const string Queries = Begin + "\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m" + End;
    private const string Space = "\n\u001b[G";
    private const string MouseOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h";
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";
    private const string PasteOn = "\u001b[?2004h";
    private const string PasteOff = "\u001b[?2004l";
    private static readonly TerminalSize TenByForty = new(40, 10);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task StartAsync_TerminalAnswers_AsksMakesRoomAndAsksForTheAreaTop()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);

        Assert.AreEqual(
            Queries + Begin + "\u001b[J" + Repeat(Space, 4) + MouseOn + PasteOn + "\u001b[4A\u001b[G\u001b[K\u001b[6n" + End,
            Text(terminal));
        Assert.AreEqual(new FzfCursorPositionEvent(3, 0), scope.StartPosition);
        Assert.IsTrue(scope.IsMouseEnabled);
        Assert.IsFalse(scope.StartsOnNewLine);
        Assert.AreEqual(3, scope.AreaTopRow);
        Assert.AreEqual(5, scope.Lines);
        Assert.IsEmpty(scope.PendingEvents);
    }

    [TestMethod]
    public async Task EndAsync_ClearOnExit_MovesToTheFirstLineErasesAndTurnsTheModesOff()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);
        int written = terminal.Writes.Count;

        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + MouseOff + PasteOff + End, Text(terminal.Writes[written].Bytes));
    }

    [TestMethod]
    public async Task EndAsync_CursorOnTheFirstLine_ErasesWithoutMovingUp()
    {
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        int written = terminal.Writes.Count;

        await scope.EndAsync(0, CancellationToken.None);

        Assert.AreEqual(Begin + "\r\u001b[J" + PasteOff + End, Text(terminal.Writes[written].Bytes));
    }

    [TestMethod]
    public async Task StartAsync_TerminalNeverAnswers_WaitsHalfASecondThenGoesOnWithoutTheMouse()
    {
        ScriptedTerminal terminal = new(TenByForty);
        ManualTimerClock clock = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), clock, CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(499));
        bool doneBeforeTimeout = starting.IsCompleted;
        clock.Advance(TimeSpan.FromMilliseconds(1));
        FzfInlineScope scope = await starting;

        Assert.IsFalse(doneBeforeTimeout);
        Assert.AreEqual(Queries + Begin + "\u001b[J" + Repeat(Space, 4) + PasteOn + "\u001b[4A\u001b[G\u001b[K" + End, Text(terminal));
        Assert.IsNull(scope.StartPosition);
        Assert.IsFalse(scope.IsMouseEnabled);
        Assert.IsNull(scope.AreaTopRow);
    }

    [TestMethod]
    public async Task EndAsync_TerminalNeverAnswered_TurnsOnlyPasteModeOff()
    {
        ScriptedTerminal terminal = new(TenByForty);
        ManualTimerClock clock = new();
        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), clock, CancellationToken.None);
        clock.Advance(FzfInlineScope.QueryTimeout);
        FzfInlineScope scope = await starting;
        int written = terminal.Writes.Count;

        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + PasteOff + End, Text(terminal.Writes[written].Bytes));
    }

    [TestMethod]
    public async Task StartAsync_AreaTopNeverAnswered_KeepsTheMouseAndLeavesTheTopUnknown()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        ManualTimerClock clock = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), clock, CancellationToken.None);
        clock.Advance(FzfInlineScope.QueryTimeout);
        FzfInlineScope scope = await starting;

        Assert.IsTrue(scope.IsMouseEnabled);
        Assert.IsNull(scope.AreaTopRow);
    }

    [TestMethod]
    public async Task StartAsync_OnlyOneAnswerInTime_UsesItAndRubsNothingOut()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfCursorPositionEvent(3, 0));
        ManualTimerClock clock = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5, Mouse: false), clock, CancellationToken.None);
        clock.Advance(FzfInlineScope.QueryTimeout);
        FzfInlineScope scope = await starting;

        Assert.AreEqual(new FzfCursorPositionEvent(3, 0), scope.StartPosition);
        Assert.HasCount(2, terminal.Writes);
    }

    [TestMethod]
    public async Task StartAsync_CursorAfterText_StartsOnTheNextLineAndEndReturnsToTheText()
    {
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5), new FzfCursorPositionEvent(3, 5), new FzfCursorPositionEvent(3, 5));
        int written = terminal.Writes.Count;

        await scope.EndAsync(4, CancellationToken.None);

        Assert.IsTrue(scope.StartsOnNewLine);
        Assert.AreEqual(
            Queries + Begin + Space + "\u001b[J" + Repeat(Space, 4) + MouseOn + PasteOn + "\u001b[4A\u001b[G\u001b[K\u001b[6n" + End,
            Text(terminal.Writes.Take(written)));
        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J\u001b[A\u001b[6G" + MouseOff + PasteOff + End, Text(terminal.Writes[written].Bytes));
    }

    [TestMethod]
    public async Task StartAsync_NoClear_SavesTheCursorAndEndRestoresIt()
    {
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5, ClearOnExit: false), new FzfCursorPositionEvent(3, 5), new FzfCursorPositionEvent(3, 5));
        int written = terminal.Writes.Count;

        await scope.EndAsync(4, CancellationToken.None);

        Assert.IsFalse(scope.StartsOnNewLine);
        Assert.AreEqual(
            Queries + Begin + Repeat(Space, 4) + MouseOn + PasteOn + "\u001b[4A\u001b[G\u001b[K\u001b7\u001b[6n" + End,
            Text(terminal.Writes.Take(written)));
        Assert.AreEqual(Begin + "\u001b8" + MouseOff + PasteOff + End, Text(terminal.Writes[written].Bytes));
    }

    [TestMethod]
    public async Task StartAsync_PasteQueryLeftACharacter_RubsItOut()
    {
        (ScriptedTerminal terminal, _) = await StartAnsweredAsync(new FzfInlineOptions(5), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 1));

        Assert.AreEqual("\b \b", Text(terminal.Writes[1].Bytes));
    }

    [TestMethod]
    [DataRow(4, 2, "\b \b\b \b")]
    [DataRow(4, 0, null)]
    [DataRow(5, 1, null)]
    public async Task StartAsync_SecondAnswer_RubsOutOnlyWhatTheCursorMovedRightOnItsRow(int row, int column, string? rubOut)
    {
        (ScriptedTerminal terminal, _) = await StartAnsweredAsync(new FzfInlineOptions(5, Mouse: false), new FzfCursorPositionEvent(4, 0), new FzfCursorPositionEvent(row, column));

        Assert.AreEqual(rubOut is null ? 2 : 3, terminal.Writes.Count);
        if (rubOut is not null)
        {
            Assert.AreEqual(rubOut, Text(terminal.Writes[1].Bytes));
        }
    }

    [TestMethod]
    public async Task StartAsync_MouseOff_NeitherTurnsTheMouseOnNorAsksForTheAreaTop()
    {
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));

        Assert.AreEqual(Queries + Begin + "\u001b[J" + Repeat(Space, 4) + PasteOn + "\u001b[4A\u001b[G\u001b[K" + End, Text(terminal));
        Assert.IsFalse(scope.IsMouseEnabled);
        Assert.IsNull(scope.AreaTopRow);
    }

    [TestMethod]
    public async Task StartAsync_KeysTypedDuringTheWait_KeepsThemInOrder()
    {
        FzfKeyEvent typedA = new(FzfKey.Character, FzfKeyModifiers.None, new Rune('a'), "a"u8.ToArray());
        FzfKeyEvent typedB = new(FzfKey.Character, FzfKeyModifiers.None, new Rune('b'), "b"u8.ToArray());
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(typedA, new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0), typedB, new FzfCursorPositionEvent(3, 0));

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);

        CollectionAssert.AreEqual(new FzfTerminalEvent[] { typedA, typedB }, scope.PendingEvents.ToArray());
        Assert.AreEqual(3, scope.AreaTopRow);
    }

    [TestMethod]
    [DataRow("--height 5", 5)]
    [DataRow("--height 50%", 10)]
    [DataRow("--height ~8", 5)]
    [DataRow("--height -3", 7)]
    [DataRow("--height 2 --min-height 4", 3)]
    [DataRow("--height 1 --min-height 1", 3)]
    public async Task StartAsync_ResolvedHeight_PrintsALineFeedPerLineAfterTheFirstAndMovesBackUp(string measuredOptions, int resolvedLines)
    {
        // The line counts fzf 0.76.0 reserved for these options on the 10-row terminal; FzfSizes resolves them.
        (ScriptedTerminal terminal, _) = await StartAnsweredAsync(new FzfInlineOptions(resolvedLines, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));

        Assert.AreEqual(
            Queries + Begin + "\u001b[J" + Repeat(Space, resolvedLines - 1) + PasteOn + $"\u001b[{resolvedLines - 1}A\u001b[G\u001b[K" + End,
            Text(terminal),
            measuredOptions);
    }

    [TestMethod]
    public async Task StartAsync_OneLine_NeitherMakesRoomNorMovesUp()
    {
        (ScriptedTerminal terminal, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(1, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        int written = terminal.Writes.Count;

        await scope.EndAsync(0, CancellationToken.None);

        Assert.AreEqual(Queries + Begin + "\u001b[J" + PasteOn + "\u001b[G\u001b[K" + End, Text(terminal.Writes.Take(written)));
    }

    [TestMethod]
    public async Task StartAsync_CallerCancelsTheWait_Throws()
    {
        ScriptedTerminal terminal = new(TenByForty);
        using CancellationTokenSource caller = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), caller.Token);
        await caller.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await starting);
    }

    [TestMethod]
    public async Task StartAsync_InvalidArguments_Throw()
    {
        ScriptedTerminal terminal = new(TenByForty);
        FzfInlineOptions options = new(5);
        ManualTimerClock clock = new();

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await FzfInlineScope.StartAsync(null!, options, clock, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await FzfInlineScope.StartAsync(terminal, null!, clock, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await FzfInlineScope.StartAsync(terminal, options, null!, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(async () => await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(0), clock, CancellationToken.None));
        Assert.IsEmpty(terminal.Writes);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(5)]
    public async Task EndAsync_CursorRowOutsideTheLines_Throws(int cursorFrameRow)
    {
        (_, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(async () => await scope.EndAsync(cursorFrameRow, CancellationToken.None));
    }

    [TestMethod]
    public async Task EndAsync_SecondTime_Throws()
    {
        (_, FzfInlineScope scope) = await StartAnsweredAsync(new FzfInlineOptions(5, Mouse: false), new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        await scope.EndAsync(0, CancellationToken.None);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () => await scope.EndAsync(0, CancellationToken.None));
    }

    private static async Task<(ScriptedTerminal Terminal, FzfInlineScope Scope)> StartAnsweredAsync(FzfInlineOptions options, params FzfCursorPositionEvent[] answers)
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(answers);
        if (options.Mouse)
        {
            terminal.Enqueue(answers[0]);
        }

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, options, new ManualTimerClock(), CancellationToken.None);
        return (terminal, scope);
    }

    private static string Repeat(string text, int times) => string.Concat(Enumerable.Repeat(text, times));

    private static string Text(ScriptedTerminal terminal) => Text(terminal.WrittenBytes());

    private static string Text(IEnumerable<ScriptedWrite> writes) => Text([.. writes.SelectMany(write => write.Bytes)]);

    private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);

    private static AnsiScreen Replay(AnsiScreen screen, byte[] bytes)
    {
        screen.Write(bytes);
        return screen;
    }
}
