namespace Snip.Mcp;

/// <summary>A clock on which every wait is over at once, and that adds up how long the waits were.</summary>
internal sealed class ElapsingClock : TimeProvider
{
    private long _elapsedTicks;

    public TimeSpan Elapsed => new(Interlocked.Read(ref _elapsedTicks));

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Interlocked.Add(ref _elapsedTicks, dueTime.Ticks);
        return System.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
