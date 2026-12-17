using System.Threading.Channels;

namespace Snip.Walk;

/// <summary>Walks with several threads. Each lists one directory at a time, visits its entries and queues the directories among them.</summary>
internal sealed class ParallelWalk(WalkSteps steps, int threadCount)
{
    private readonly Channel<WalkedDirectory> _directories = Channel.CreateUnbounded<WalkedDirectory>();

    // Directories queued or being worked on, and the search roots as one more. At zero the walk is over.
    private int _unfinished = 1;

    /// <summary>Walks every tree under <paramref name="roots"/>.</summary>
    public Task RunAsync(IEnumerable<WalkCandidate> roots) =>
        Task.WhenAll([Task.Run(() => VisitAll(() => roots)), .. Enumerable.Range(0, threadCount).Select(_ => Task.Run(WorkAsync))]);

    private async Task WorkAsync()
    {
        await foreach (WalkedDirectory directory in _directories.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            VisitAll(() => steps.List(directory));
        }
    }

    private void VisitAll(Func<IEnumerable<WalkCandidate>> list)
    {
        try
        {
            // After a stop the queue is still emptied, without listing, so that the other threads come to an end.
            foreach (WalkCandidate candidate in steps.IsStopped ? [] : list().TakeWhile(_ => !steps.IsStopped))
            {
                if (steps.Visit(candidate) is WalkedDirectory directory)
                {
                    Interlocked.Increment(ref _unfinished);
                    _directories.Writer.TryWrite(directory);
                }
            }
        }
        catch
        {
            steps.Stop();
            throw;
        }
        finally
        {
            if (Interlocked.Decrement(ref _unfinished) == 0)
            {
                _directories.Writer.Complete();
            }
        }
    }
}
