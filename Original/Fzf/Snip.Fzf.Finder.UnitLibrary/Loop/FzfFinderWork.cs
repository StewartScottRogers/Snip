using System.Threading.Channels;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// The finder's one queue: keys, candidates, search results and timers all post a step here, and the loop runs the steps
/// one at a time, so the finder's state needs no locks.
/// </summary>
internal sealed class FzfFinderWork
{
    private readonly Channel<Func<CancellationToken, ValueTask>> steps =
        Channel.CreateUnbounded<Func<CancellationToken, ValueTask>>(new UnboundedChannelOptions { SingleReader = false });

    /// <summary>Queues a step, from any thread.</summary>
    /// <param name="step">What the loop runs.</param>
    public void Post(Func<CancellationToken, ValueTask> step) => steps.Writer.TryWrite(step);

    /// <summary>Ends the finder with <paramref name="failure"/> when the loop reaches it.</summary>
    /// <param name="failure">What went wrong away from the loop.</param>
    public void PostFailure(Exception failure) => Post(_ => ValueTask.FromException(failure));

    /// <summary>
    /// Waits for a step, then runs every step waiting by then. What they queue is left for the next call, so that the
    /// screen is drawn in between however fast the steps come.
    /// </summary>
    /// <param name="isOver">Tells whether the finder has ended, which leaves the rest of the steps.</param>
    /// <param name="cancellationToken">Cancels the wait and is given to the steps.</param>
    /// <returns>A task that ends when the steps have run.</returns>
    public async ValueTask RunWaitingAsync(Func<bool> isOver, CancellationToken cancellationToken)
    {
        await steps.Reader.WaitToReadAsync(cancellationToken);
        for (int waiting = steps.Reader.Count; waiting > 0 && !isOver(); waiting--)
        {
            Func<CancellationToken, ValueTask> step = await steps.Reader.ReadAsync(cancellationToken);
            await step(cancellationToken);
        }
    }
}
