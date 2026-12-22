using Snip.Fzf.Actions.Preview;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

/// <summary>
/// Runs preview commands one at a time, translated from the previewer goroutine of fzf 0.76.0's <c>Terminal.Loop</c>
/// (<c>src/terminal.go</c>, MIT): a new command waits until the one running has ended or been killed, and replaces another
/// that waits.
/// </summary>
/// <param name="session">The finder's state.</param>
/// <param name="pane">Shows the output.</param>
internal sealed class FzfPreviewRunner(FzfFinderSession session, FzfPreviewPane pane) : IFzfPreviewCommands
{
    private (FzfPreviewRequest Request, IReadOnlyList<KeyValuePair<string, string>> Environment)? waiting;
    private FzfPreviewRun? running;
    private long version;
    private bool isOpen;

    /// <inheritdoc/>
    public void Run(FzfPreviewRequest request)
    {
        Cancel();
        DropWaiting();
        FzfEnvironmentState state = session.Services.Get<IFzfChildEnvironmentSource>().ReadEnvironmentState();
        waiting = (request, FzfChildEnvironment.For(state, forPreview: true));

        // Not at once: the round may go on to ask for another.
        session.Work.Post(StartWaiting);
    }

    /// <inheritdoc/>
    public void Cancel() => running?.Cancel();

    /// <summary>Forgets the command that waits, if one does.</summary>
    public void DropWaiting()
    {
        waiting?.Request.Command.Dispose();
        waiting = null;
    }

    /// <summary>Lets commands run from now on: fzf holds them until it first draws the screen.</summary>
    public void Open()
    {
        if (!isOpen)
        {
            isOpen = true;
            session.Work.Post(StartWaiting);
        }
    }

    /// <summary>Kills the running command and its children, without waiting for it to end by itself, and forgets the one that waits.</summary>
    /// <returns>A task that ends when no command runs.</returns>
    public async ValueTask StopAsync()
    {
        DropWaiting();
        if (running is not null)
        {
            await running.StopAsync();
            running = null;
        }
    }

    private ValueTask StartWaiting(CancellationToken cancellationToken)
    {
        if (!isOpen || running is not null || waiting is not { } next)
        {
            return ValueTask.CompletedTask;
        }

        waiting = null;
        version++;
        if (next.Request.Command.IsRunnable)
        {
            running = new FzfPreviewRun(session, pane, version, next.Request, next.Environment);
            running.Start(onEnded: () => EndAsync(cancellationToken));
        }
        else
        {
            next.Request.Command.Dispose();
            pane.Show(new FzfPreviewOutput(version, ArraySegment<string>.Empty, 0, string.Empty));
        }

        return ValueTask.CompletedTask;
    }

    private ValueTask EndAsync(CancellationToken cancellationToken)
    {
        running = null;
        return StartWaiting(cancellationToken);
    }
}
