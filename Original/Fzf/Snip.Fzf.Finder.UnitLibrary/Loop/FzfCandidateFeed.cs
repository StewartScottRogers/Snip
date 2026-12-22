using Snip.Fzf.Source.Commands;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Brings a source's updates to the loop and shows them to searches as often as fzf 0.76.0's coordinator does while
/// it reads: after each refresh it waits 10 ms longer than the last time, up to 100 ms (<c>src/core.go</c>).
/// </summary>
internal sealed class FzfCandidateFeed : IDisposable
{
    private static readonly TimeSpan DelayStep = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan LongestDelay = TimeSpan.FromMilliseconds(100);

    private readonly FzfCandidates candidates;
    private readonly FzfFinderWork work;
    private readonly TimeProvider timeProvider;
    private readonly Func<CancellationToken, ValueTask> onRefreshed;
    private readonly FzfFinderTimer refresh;
    private CancellationTokenSource reading = new();
    private int refreshCount;
    private long lastRefresh;

    /// <summary>Creates a feed that reads nothing yet.</summary>
    /// <param name="candidates">The candidates to fill.</param>
    /// <param name="work">The loop's queue.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="onRefreshed">Called on the loop after each refresh of the candidates.</param>
    public FzfCandidateFeed(FzfCandidates candidates, FzfFinderWork work, TimeProvider timeProvider, Func<CancellationToken, ValueTask> onRefreshed)
    {
        this.candidates = candidates;
        this.work = work;
        this.timeProvider = timeProvider;
        this.onRefreshed = onRefreshed;
        refresh = new FzfFinderTimer(work, timeProvider, RefreshAsync);
    }

    /// <summary>Reads <paramref name="source"/> from now on; whatever was read until now is stopped and sends nothing more.</summary>
    /// <param name="source">The source.</param>
    public void SwitchTo(IFzfCandidateSource source)
    {
        reading.Cancel();
        reading = new CancellationTokenSource();
        refreshCount = 0;
        refresh.Stop();
        _ = ReadAsync(source, reading.Token);
    }

    /// <summary>Stops reading. A blocked read is left behind: the process is about to end, as in fzf.</summary>
    public void Dispose()
    {
        reading.Cancel();
        refresh.Dispose();
    }

    private async Task ReadAsync(IFzfCandidateSource source, CancellationToken stopped)
    {
        try
        {
            Task running = source.RunAsync(stopped);
            await foreach (FzfCandidateUpdate update in source.Updates.ReadAllAsync(stopped))
            {
                work.Post(cancellationToken => stopped.IsCancellationRequested ? ValueTask.CompletedTask : ArriveAsync(update, cancellationToken));
            }

            await running;
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
            // Another source took over, or the finder ended.
        }
        catch (Exception failure)
        {
            work.PostFailure(failure);
        }
    }

    private ValueTask ArriveAsync(FzfCandidateUpdate update, CancellationToken cancellationToken)
    {
        candidates.Apply(update);
        TimeSpan wait = TimeUntilRefresh();
        if (update.EndsCommand || wait <= TimeSpan.Zero)
        {
            refresh.Stop();
            return RefreshAsync(cancellationToken);
        }

        if (!refresh.IsRunning)
        {
            refresh.StartOnce(wait);
        }

        return ValueTask.CompletedTask;
    }

    private TimeSpan TimeUntilRefresh()
    {
        TimeSpan delay = DelayStep * refreshCount;
        return (delay < LongestDelay ? delay : LongestDelay) - timeProvider.GetElapsedTime(lastRefresh);
    }

    private ValueTask RefreshAsync(CancellationToken cancellationToken)
    {
        refreshCount++;
        lastRefresh = timeProvider.GetTimestamp();
        candidates.Refresh();
        return onRefreshed(cancellationToken);
    }
}
