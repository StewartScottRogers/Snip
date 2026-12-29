namespace Snip.Mcp;

/// <summary>A clock on which every wait is over at once, until it is stopped, and that adds up how long those waits were.</summary>
internal sealed class ElapsingClock : TimeProvider
{
    private long _elapsedTicks;
    private volatile bool _isStopped;

    public TimeSpan Elapsed => new(Interlocked.Read(ref _elapsedTicks));

    /// <summary>Makes every later wait take as long as it says, and adds none of them.</summary>
    public void Stop() => _isStopped = true;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (_isStopped)
        {
            return System.CreateTimer(callback, state, dueTime, period);
        }

        Interlocked.Add(ref _elapsedTicks, dueTime.Ticks);
        return System.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
