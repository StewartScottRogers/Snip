using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>
/// What fzf 0.76.0 asks the terminal when a finder starts, full screen or not (<c>queryStartup</c> in <c>src/tui/light_unix.go</c>,
/// MIT): where the cursor is (<c>ESC[6n</c>), whether bracketed paste mode is on (<c>ESC[?2004$p</c>), and where the cursor is again.
/// In Apple's Terminal.app, which prints the paste mode query's final <c>p</c> over existing text, it asks only where the cursor is.
/// </summary>
public static class FzfStartupQuery
{
    private const string Queries = "\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m";
    private const string CursorQuery = "\u001b[6n\u001b[0m";

    // TERM_PROGRAM as Terminal.app sets it; fzf compares it byte for byte.
    private const string AppleTerminal = "Apple_Terminal";

    /// <summary>Asks, and waits up to <see cref="FzfInlineScope.QueryTimeout"/> for the answers.</summary>
    /// <param name="terminal">The terminal, already in raw mode.</param>
    /// <param name="terminalProgram">The <c>TERM_PROGRAM</c> variable, null when it is not set.</param>
    /// <param name="timeProvider">The clock the wait runs on.</param>
    /// <param name="cancellationToken">Cancels the writes and the wait, which then throws.</param>
    /// <returns>What the terminal answered in time.</returns>
    /// <exception cref="ArgumentNullException">The terminal or the clock is null.</exception>
    public static async ValueTask<FzfStartupAnswers> AskAsync(IFzfTerminal terminal, string? terminalProgram, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(terminal);
        ArgumentNullException.ThrowIfNull(timeProvider);

        bool asksPasteMode = terminalProgram != AppleTerminal;
        await SynchronizedUpdate.WriteAsync(terminal, asksPasteMode ? Queries : CursorQuery, cancellationToken);
        List<FzfTerminalEvent> others = [];
        TerminalAnswers answers = await CursorReportWait.ReadAnswersAsync(terminal, asksPasteMode ? 2 : 1, FzfInlineScope.QueryTimeout, timeProvider, others, cancellationToken);
        FzfCursorPositionEvent? before = answers.CursorPositions.ElementAtOrDefault(0);
        await EraseQueryArtifactAsync(terminal, before, answers.CursorPositions.ElementAtOrDefault(1), cancellationToken);

        // A paste mode report nobody asked for says nothing, as fzf reads none then (measured).
        return new FzfStartupAnswers(before, asksPasteMode && answers.PasteMode is { IsOn: true }, others);
    }

    private static ValueTask EraseQueryArtifactAsync(IFzfTerminal terminal, FzfCursorPositionEvent? before, FzfCursorPositionEvent? after, CancellationToken cancellationToken)
    {
        // A terminal that does not know the paste mode query may print its final 'p': fzf rubs it out.
        if (before is null || after is null || after.Row != before.Row || after.Column <= before.Column)
        {
            return ValueTask.CompletedTask;
        }

        string rubOut = string.Concat(Enumerable.Repeat("\b \b", after.Column - before.Column));
        return terminal.WriteAsync(Encoding.UTF8.GetBytes(rubOut), cancellationToken);
    }
}
