using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>
/// What fzf 0.76.0 asks the terminal when a finder starts, full screen or not (<c>queryStartup</c> in <c>src/tui/light_unix.go</c>,
/// MIT): where the cursor is (<c>ESC[6n</c>), whether bracketed paste mode is on (<c>ESC[?2004$p</c>), and where the cursor is again.
/// </summary>
public static class FzfStartupQuery
{
    private const string Queries = "\u001b[6n\u001b[?2004$p\u001b[6n\u001b[0m";

    /// <summary>Asks, and waits up to <see cref="FzfInlineScope.QueryTimeout"/> for the answers.</summary>
    /// <param name="terminal">The terminal, already in raw mode.</param>
    /// <param name="timeProvider">The clock the wait runs on.</param>
    /// <param name="cancellationToken">Cancels the writes and the wait, which then throws.</param>
    /// <returns>What the terminal answered in time.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static async ValueTask<FzfStartupAnswers> AskAsync(IFzfTerminal terminal, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(terminal);
        ArgumentNullException.ThrowIfNull(timeProvider);

        await SynchronizedUpdate.WriteAsync(terminal, Queries, cancellationToken);
        List<FzfTerminalEvent> others = [];
        TerminalAnswers answers = await CursorReportWait.ReadAnswersAsync(terminal, 2, FzfInlineScope.QueryTimeout, timeProvider, others, cancellationToken);
        FzfCursorPositionEvent? before = answers.CursorPositions.ElementAtOrDefault(0);
        await EraseQueryArtifactAsync(terminal, before, answers.CursorPositions.ElementAtOrDefault(1), cancellationToken);
        return new FzfStartupAnswers(before, answers.PasteMode is { IsOn: true }, others);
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
