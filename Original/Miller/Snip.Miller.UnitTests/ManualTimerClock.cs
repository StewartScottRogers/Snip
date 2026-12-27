namespace Snip.Miller;

/// <summary>A clock whose one timer goes off only when a test says so.</summary>
internal sealed class ManualTimerClock : TimeProvider
{
    private Action? goOff;

    /// <summary>Gets the time the timer is set to, or <see langword="null"/> while it is not running.</summary>
    public TimeSpan? DueTime { get; private set; }

    /// <summary>Gets a value indicating whether the timer was disposed.</summary>
    public bool TimerIsDisposed { get; private set; }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        this.goOff = () => callback(state);
        this.DueTime = Running(dueTime);
        return new Timer(this);
    }

    public void GoOff()
    {
        Assert.IsNotNull(this.DueTime, "The timer is not running.");
        this.goOff!();
    }

    /// <summary>Runs the callback as a real timer may: after it was stopped, because it was already on its way.</summary>
    public void GoOffLate() => this.goOff!();

    private static TimeSpan? Running(TimeSpan dueTime) => dueTime == Timeout.InfiniteTimeSpan ? null : dueTime;

    private sealed class Timer(ManualTimerClock clock) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            clock.DueTime = Running(dueTime);
            return true;
        }

        public void Dispose() => clock.TimerIsDisposed = true;

        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
