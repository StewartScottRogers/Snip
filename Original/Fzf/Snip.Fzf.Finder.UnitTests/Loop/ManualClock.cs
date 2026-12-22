namespace Snip.Fzf.Finder.Loop;

/// <summary>A clock whose time and timers move only when a test advances it.</summary>
internal sealed class ManualClock : TimeProvider
{
    private readonly Lock gate = new();
    private readonly List<ManualTimer> armed = [];
    private readonly List<(TimeSpan Delay, TaskCompletionSource Armed)> waiters = [];
    private TimeSpan now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        lock (gate)
        {
            return now.Ticks;
        }
    }

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch + TimeSpan.FromTicks(GetTimestamp());

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ManualTimer timer = new(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Waits until a timer is due exactly <paramref name="delay"/> from now, then moves the clock on by as much and fires what is due.</summary>
    public async Task ElapseAsync(TimeSpan delay)
    {
        await WhenArmedAsync(delay).WaitAsync(FinderRun.Patience);
        Advance(delay);
    }

    /// <summary>Moves the clock on and fires every timer now due.</summary>
    public void Advance(TimeSpan elapsed)
    {
        List<ManualTimer> due;
        lock (gate)
        {
            now += elapsed;
            due = [.. armed.Where(timer => timer.DueAt <= now)];
            armed.RemoveAll(due.Contains);
        }

        due.ForEach(timer => timer.Fire());
    }

    private Task WhenArmedAsync(TimeSpan delay)
    {
        lock (gate)
        {
            if (armed.Any(timer => timer.DueAt == now + delay))
            {
                return Task.CompletedTask;
            }

            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((delay, reached));
            return reached.Task;
        }
    }

    private void Arm(ManualTimer timer, TimeSpan dueTime)
    {
        lock (gate)
        {
            armed.Remove(timer);
            if (dueTime == Timeout.InfiniteTimeSpan)
            {
                return;
            }

            timer.DueAt = now + dueTime;
            armed.Add(timer);
            foreach ((TimeSpan _, TaskCompletionSource reached) in waiters.Where(waiter => waiter.Delay == dueTime))
            {
                reached.TrySetResult();
            }
        }
    }

    private void Disarm(ManualTimer timer)
    {
        lock (gate)
        {
            armed.Remove(timer);
        }
    }

    private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
    {
        public TimeSpan DueAt { get; set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            clock.Arm(this, dueTime);
            return true;
        }

        public void Fire() => callback(state);

        public void Dispose() => clock.Disarm(this);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
