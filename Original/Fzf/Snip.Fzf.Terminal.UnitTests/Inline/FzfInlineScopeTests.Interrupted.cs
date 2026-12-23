using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>An FzfInlineScope whose start is cancelled, so the caller never gets one to end.</summary>
public sealed partial class FzfInlineScopeTests
{
    [TestMethod]
    [DataRow(1, PasteOn)]
    [DataRow(2, PasteOff)]
    public async Task StartAsync_CancelledWhileTheAreaTopIsAsked_ErasesTheLinesAndPutsTheModesBack(int setting, string pasteMode)
    {
        ScriptedTerminal terminal = new(TenByForty);
        terminal.Enqueue(FourthRow, new FzfPasteModeReportEvent(setting), FourthRow);
        using CancellationTokenSource cancelling = new();

        ValueTask<FzfInlineScope> starting = FzfInlineScope.StartAsync(terminal, new FzfInlineOptions(5), new ManualTimerClock(), cancelling.Token);
        await cancelling.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await starting);
        Assert.HasCount(3, terminal.Writes);
        Assert.AreEqual(Begin + "\r\u001b[J" + MouseOff + pasteMode + End, Text(terminal.Writes[^1].Bytes));
    }
}
