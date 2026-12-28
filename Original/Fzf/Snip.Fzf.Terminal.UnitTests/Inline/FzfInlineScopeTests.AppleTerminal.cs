using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>
/// What FzfInlineScope asks with and without <c>TERM_PROGRAM=Apple_Terminal</c>, pinned from fzf 0.76.0
/// (fzf-0.76.0-linux_amd64, Linux container) measured on 2026-12-27 on a 10-row, 40-column pseudo-terminal with
/// <c>--height=5</c> and the reply <c>ESC[4;1R</c> to each cursor position request.
/// </summary>
public sealed partial class FzfInlineScopeTests
{
    private const string CursorQueryAlone = Begin + "\u001b[6n\u001b[0m" + End;

    [TestMethod]
    [DataRow(null, Queries)]
    [DataRow("", Queries)]
    [DataRow("iTerm.app", Queries)]
    [DataRow("apple_terminal", Queries)]
    [DataRow("Apple_Terminal", CursorQueryAlone)]
    public async Task StartAsync_TerminalProgram_AsksForThePasteModeExceptInAppleTerminal(string? terminalProgram, string startup)
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(Enumerable.Repeat<FzfTerminalEvent>(FourthRow, startup == Queries ? 3 : 2).ToArray());

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5, TerminalProgram: terminalProgram), new ManualTimerClock(), CancellationToken.None);

        Assert.AreEqual(
            startup + Begin + "\u001b[J" + Repeat(Space, 4) + MouseOn + PasteOn + "\u001b[4A\u001b[G\u001b[K\u001b[6n" + End,
            Text(terminal));
        Assert.AreEqual(3, scope.AreaTopRow);
    }

    [TestMethod]
    public async Task EndAsync_AppleTerminalSendsAPasteModeReportNobodyAskedFor_TurnsPasteModeOff()
    {
        ScriptedTerminal terminal = new(TenByForty);
        FzfKeyEvent typed = new(FzfKey.Character, FzfKeyModifiers.None, new System.Text.Rune('a'), "a"u8.ToArray());
        terminal.Enqueue(new FzfPasteModeReportEvent(1), typed, FourthRow, FourthRow);

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5, TerminalProgram: "Apple_Terminal"), new ManualTimerClock(), CancellationToken.None);
        await scope.EndAsync(4, CancellationToken.None);

        Assert.IsFalse(scope.WasPasteModeOn);
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { typed }, scope.PendingEvents.ToArray());
        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + MouseOff + PasteOff + End, Text(terminal.Writes[^1].Bytes));
    }
}
