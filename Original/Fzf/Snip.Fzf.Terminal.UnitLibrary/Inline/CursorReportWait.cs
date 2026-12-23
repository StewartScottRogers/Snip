using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>
/// Waits for the terminal's answers to cursor position requests (<c>ESC[6n</c>) as fzf 0.76.0's
/// <c>queryTerminal</c> does: until every answer has come or the wait times out, whichever is first. Events
/// that are not answers (keys the user typed meanwhile) are kept, in order, for the finder to handle. Answers to the paste mode
/// query are told apart from both.
/// </summary>
internal static class CursorReportWait
{
    /// <summary>Reads events until <paramref name="wanted"/> cursor position reports have arrived or <paramref name="timeout"/> has passed.</summary>
    /// <param name="terminal">The terminal to read from.</param>
    /// <param name="wanted">How many reports to wait for.</param>
    /// <param name="timeout">How long to wait in all.</param>
    /// <param name="timeProvider">The clock the timeout runs on.</param>
    /// <param name="otherEvents">Receives every event read that is not an answer.</param>
    /// <param name="cancellationToken">Cancels the wait, which then throws.</param>
    /// <returns>What the terminal answered in time.</returns>
    public static async ValueTask<TerminalAnswers> ReadAnswersAsync(
        IFzfTerminal terminal,
        int wanted,
        TimeSpan timeout,
        TimeProvider timeProvider,
        List<FzfTerminalEvent> otherEvents,
        CancellationToken cancellationToken)
    {
        List<FzfCursorPositionEvent> reports = [];
        FzfPasteModeReportEvent? pasteMode = null;
        using CancellationTokenSource deadline = new(timeout, timeProvider);
        using CancellationTokenSource waitOrCaller = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        while (reports.Count < wanted)
        {
            FzfTerminalEvent? next = await ReadBeforeDeadlineAsync(terminal, waitOrCaller.Token, cancellationToken);
            if (next is null)
            {
                break;
            }

            switch (next)
            {
                case FzfCursorPositionEvent report:
                    reports.Add(report);
                    break;
                case FzfPasteModeReportEvent report:
                    // As fzf, the first answer counts.
                    pasteMode ??= report;
                    break;
                default:
                    otherEvents.Add(next);
                    break;
            }
        }

        return new TerminalAnswers(reports, pasteMode);
    }

    private static async ValueTask<FzfTerminalEvent?> ReadBeforeDeadlineAsync(IFzfTerminal terminal, CancellationToken waitOrCaller, CancellationToken caller)
    {
        try
        {
            return await terminal.ReadEventAsync(waitOrCaller);
        }
        catch (OperationCanceledException) when (!caller.IsCancellationRequested)
        {
            return null;
        }
    }
}
