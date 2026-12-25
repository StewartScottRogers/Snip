namespace Snip.Gdu;

/// <summary>A clock that always reads one instant, so no time passes between two timestamps either. A timer it makes ticks only when the test says so.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private Action _tick = () => throw new InvalidOperationException("Nothing asked for a timer.");

    /// <summary>Gets the period of each timer made, in order.</summary>
    public List<TimeSpan> TimerPeriods { get; } = [];

    public override DateTimeOffset GetUtcNow() => now;

    public override long GetTimestamp() => 0;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        TimerPeriods.Add(period);
        _tick = () => callback(state);
        return new SilentTimer();
    }

    /// <summary>Lets the last timer made tick once.</summary>
    public void Tick() => _tick();

    private sealed class SilentTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
            // Nothing is held.
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
