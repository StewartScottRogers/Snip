using System.Text;
using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.Fzf.Terminal.UnitTests.Input;
using Snip.Fzf.Terminal.UnitTests.Platform;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>
/// The bracketed paste mode FzfInlineScope ends with, pinned from fzf 0.76.0 (fzf-0.76.0-linux_amd64, Linux container) measured on
/// 2026-12-22 as the other bytes are, with the replies <c>ESC[4;1R</c>, the ones named here, <c>ESC[4;1R</c>.
/// </summary>
public sealed partial class FzfInlineScopeTests
{
    private static readonly FzfCursorPositionEvent FourthRow = new(3, 0);

    [TestMethod]
    [DataRow(new int[0], PasteOff)]
    [DataRow(new[] { 0 }, PasteOff)]
    [DataRow(new[] { 1 }, PasteOn)]
    [DataRow(new[] { 2 }, PasteOff)]
    [DataRow(new[] { 3 }, PasteOn)]
    [DataRow(new[] { 4 }, PasteOff)]
    [DataRow(new[] { 0, 1 }, PasteOff)]
    [DataRow(new[] { 2, 1 }, PasteOff)]
    [DataRow(new[] { 1, 2 }, PasteOn)]
    public async Task EndAsync_PasteModeReported_LeavesTheModeAsTheFirstReportSaidItWas(int[] settings, string pasteMode)
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue([FourthRow, .. settings.Select(setting => new FzfPasteModeReportEvent(setting)), FourthRow, FourthRow]);

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);
        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + MouseOff + pasteMode + End, Text(terminal.Writes[^1].Bytes));
        Assert.AreEqual(pasteMode == PasteOn, scope.WasPasteModeOn);
        Assert.IsEmpty(scope.PendingEvents);
    }

    [TestMethod]
    public async Task EndAsync_NoClearAndPasteModeWasOn_RestoresTheCursorAndLeavesItOn()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(FourthRow, new FzfPasteModeReportEvent(1), FourthRow, FourthRow);

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5, ClearOnExit: false), new ManualTimerClock(), CancellationToken.None);
        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b8" + MouseOff + PasteOn + End, Text(terminal.Writes[^1].Bytes));
    }

    [TestMethod]
    public async Task EndAsync_OnlyThePasteModeReported_LeavesItOnWithoutTheMouse()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(new FzfPasteModeReportEvent(1));
        ManualTimerClock clock = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), clock, CancellationToken.None);
        clock.Advance(FzfInlineScope.QueryTimeout);
        FzfInlineScope scope = await starting;
        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + PasteOn + End, Text(terminal.Writes[^1].Bytes));
    }

    [TestMethod]
    public async Task EndAsync_PasteModeReportedAfterTheStartupAnswers_TurnsItOff()
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(FourthRow, FourthRow, new FzfPasteModeReportEvent(1), FourthRow);

        FzfInlineScope scope = await FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), CancellationToken.None);
        await scope.EndAsync(4, CancellationToken.None);

        Assert.AreEqual(Begin + "\u001b[4A\r\u001b[J" + MouseOff + PasteOff + End, Text(terminal.Writes[^1].Bytes));
        Assert.IsEmpty(scope.PendingEvents);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task StartAsync_ReportThatNeverEnds_StartsAfterTheTimeoutAndTypesNothing()
    {
        ManualTimerClock timeout = new();
        FakeTerminalDevice device = new(new ManualClock());
        device.Input.Enqueue("\u001b[?2004;"u8.ToArray());
        device.OnRead = () =>
        {
            device.Input.Enqueue(Encoding.ASCII.GetBytes(new string('1', 1000)));
            timeout.Advance(TimeSpan.FromMilliseconds(10));
        };
        FzfTerminalOpening opening = ControllingTerminal.Open(() => device, (_, _) => new FakeTerminalDevice.Watch(() => { }), () => TerminalColourDepth.None, _ => null, TimeProvider.System);
        using FzfTerminalOpened opened = Assert.IsInstanceOfType<FzfTerminalOpened>(opening);

        FzfInlineScope scope = await FzfInlineScope.StartAsync(opened.Terminal, new FzfInlineOptions(5), timeout, TestContext.CancellationToken);

        Assert.IsNull(scope.StartPosition);
        Assert.IsFalse(scope.WasPasteModeOn);
        Assert.IsEmpty(scope.PendingEvents);
    }
}
