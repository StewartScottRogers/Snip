using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Inline;

/// <summary>What <see cref="FzfStartupQuery"/> gives back; <see cref="FzfInlineScopeTests"/> pins its bytes and waits.</summary>
[TestClass]
public sealed class FzfStartupQueryTests
{
    [TestMethod]
    public async Task AskAsync_Answered_TellsTheAnswersFromTheKeysTyped()
    {
        ScriptedTerminal terminal = new(new TerminalSize(40, 10));
        FzfResizeEvent other = new(new TerminalSize(40, 12));
        terminal.Enqueue(new FzfCursorPositionEvent(3, 2), other, new FzfPasteModeReportEvent(3), new FzfCursorPositionEvent(3, 2));

        FzfStartupAnswers answers = await FzfStartupQuery.AskAsync(terminal, null, new ManualTimerClock(), CancellationToken.None);

        Assert.AreEqual(new FzfCursorPositionEvent(3, 2), answers.CursorPosition);
        Assert.IsTrue(answers.WasPasteModeOn);
        CollectionAssert.AreEqual(new FzfTerminalEvent[] { other }, answers.OtherEvents.ToArray());
    }

    [TestMethod]
    public async Task AskAsync_NullArgument_Throws()
    {
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await FzfStartupQuery.AskAsync(null!, null, TimeProvider.System, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await FzfStartupQuery.AskAsync(new ScriptedTerminal(new TerminalSize(40, 10)), null, null!, CancellationToken.None));
    }
}
