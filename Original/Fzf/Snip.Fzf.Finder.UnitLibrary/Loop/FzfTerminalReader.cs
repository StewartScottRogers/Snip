using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Reads the terminal's events for the loop. As in fzf, the next one is read only when the last has been handled, so a
/// command an action runs on the terminal gets the keys typed after it. <see cref="StopAsync"/> ends a read under way.
/// </summary>
/// <param name="terminal">The terminal.</param>
/// <param name="work">The loop's queue.</param>
/// <param name="onEvent">The step the loop runs for each event.</param>
internal sealed class FzfTerminalReader(IFzfTerminal terminal, FzfFinderWork work, Func<FzfTerminalEvent, CancellationToken, ValueTask> onEvent)
{
    private CancellationTokenSource stopping = new();
    private Task reading = Task.CompletedTask;

    /// <summary>Starts reading.</summary>
    /// <param name="alreadyRead">Events read before now, handled first.</param>
    public void Start(IReadOnlyList<FzfTerminalEvent> alreadyRead)
    {
        stopping = new CancellationTokenSource();
        reading = ReadAsync(alreadyRead, stopping.Token);
    }

    /// <summary>Stops reading.</summary>
    /// <returns>A task that ends when no read is under way.</returns>
    public async Task StopAsync()
    {
        await stopping.CancelAsync();
        await reading;
    }

    private async Task ReadAsync(IReadOnlyList<FzfTerminalEvent> alreadyRead, CancellationToken stopped)
    {
        try
        {
            foreach (FzfTerminalEvent terminalEvent in alreadyRead)
            {
                await HandOverAsync(terminalEvent, stopped);
            }

            while (true)
            {
                await HandOverAsync(await terminal.ReadEventAsync(stopped), stopped);
            }
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
            // Stopped.
        }
        catch (Exception failure)
        {
            work.PostFailure(failure);
        }
    }

    private Task HandOverAsync(FzfTerminalEvent terminalEvent, CancellationToken stopped)
    {
        TaskCompletionSource handled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        work.Post(async cancellationToken =>
        {
            await onEvent(terminalEvent, cancellationToken);
            handled.TrySetResult();
        });
        return handled.Task.WaitAsync(stopped);
    }
}
