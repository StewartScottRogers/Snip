namespace Snip.Fzf.Finder.Loop;

/// <summary>A timer whose step runs on the finder's loop. A repeating one waits for its last step to run before it queues the next, as Go's tickers do.</summary>
internal sealed class FzfFinderTimer : IDisposable
{
    private readonly FzfFinderWork work;
    private readonly Func<CancellationToken, ValueTask> onElapsed;
    private readonly ITimer timer;
    private TimeSpan interval = Timeout.InfiniteTimeSpan;
    private int isQueued;

    /// <summary>Creates a timer that is not running.</summary>
    /// <param name="work">The loop's queue.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="onElapsed">The step each expiry queues.</param>
    public FzfFinderTimer(FzfFinderWork work, TimeProvider timeProvider, Func<CancellationToken, ValueTask> onElapsed)
    {
        this.work = work;
        this.onElapsed = onElapsed;
        timer = timeProvider.CreateTimer(_ => Elapse(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Gets a value indicating whether the timer was started and its step has not run since, or it repeats.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Queues the step once, after <paramref name="delay"/>.</summary>
    /// <param name="delay">How long to wait.</param>
    public void StartOnce(TimeSpan delay) => Start(delay, Timeout.InfiniteTimeSpan);

    /// <summary>Queues the step every <paramref name="period"/>.</summary>
    /// <param name="period">The time between steps.</param>
    public void StartRepeating(TimeSpan period) => Start(period, period);

    /// <summary>Stops the timer; a step already queued does nothing.</summary>
    public void Stop() => Start(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

    /// <inheritdoc/>
    public void Dispose() => timer.Dispose();

    private void Start(TimeSpan delay, TimeSpan period)
    {
        IsRunning = delay != Timeout.InfiniteTimeSpan;
        interval = period;
        timer.Change(delay, Timeout.InfiniteTimeSpan);
    }

    private void Elapse()
    {
        timer.Change(interval, Timeout.InfiniteTimeSpan);
        if (Interlocked.Exchange(ref isQueued, 1) == 0)
        {
            work.Post(RunAsync);
        }
    }

    private ValueTask RunAsync(CancellationToken cancellationToken)
    {
        Interlocked.Exchange(ref isQueued, 0);
        if (!IsRunning)
        {
            return ValueTask.CompletedTask;
        }

        IsRunning = interval != Timeout.InfiniteTimeSpan;
        return onElapsed(cancellationToken);
    }
}
