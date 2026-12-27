namespace Snip.Miller;

/// <summary>
/// The system's clock, with timers whose callbacks run on a thread of the timer's own, not on the thread pool. A pool whose threads all
/// wait, as for programs that <c>system</c> started, runs a timer's callback only once one of them is free; the watch over a command's
/// input must not wait so (ADR-0508). Its timers go off once: a period is not supported.
/// </summary>
internal sealed class OwnThreadTimerClock : TimeProvider
{
    /// <summary>Gets the one clock of this kind.</summary>
    public static OwnThreadTimerClock Instance { get; } = new();

    /// <inheritdoc/>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        OwnThreadTimer timer = new(callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    private sealed class OwnThreadTimer : ITimer
    {
        private const long Never = long.MaxValue;

        private readonly Lock gate = new();
        private readonly AutoResetEvent changed = new(initialState: false);
        private readonly TimerCallback callback;
        private readonly object? state;

        // In the milliseconds of Environment.TickCount64.
        private long due = Never;
        private long wakesAt = Never;
        private bool isDisposed;

        public OwnThreadTimer(TimerCallback callback, object? state)
        {
            this.callback = callback;
            this.state = state;
            new Thread(this.Run) { IsBackground = true, Name = "snip timer" }.Start();
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan)
            {
                throw new NotSupportedException("A timer of this clock goes off once.");
            }

            lock (this.gate)
            {
                if (this.isDisposed)
                {
                    return false;
                }

                this.due = dueTime == Timeout.InfiniteTimeSpan ? Never : Environment.TickCount64 + (long)dueTime.TotalMilliseconds;

                // A thread that wakes before then looks again by itself. So a watch that is set and unset at every write wakes nothing.
                if (this.due < this.wakesAt)
                {
                    this.changed.Set();
                }

                return true;
            }
        }

        public void Dispose()
        {
            lock (this.gate)
            {
                if (!this.isDisposed)
                {
                    this.isDisposed = true;
                    this.changed.Set();
                }
            }
        }

        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return ValueTask.CompletedTask;
        }

        private void Run()
        {
            while (this.TryTakeNextStep(out bool isDue, out int wait))
            {
                if (isDue)
                {
                    this.callback(this.state);
                }
                else
                {
                    this.changed.WaitOne(wait);
                }
            }

            // Nothing sets it once the timer is disposed.
            this.changed.Dispose();
        }

        private bool TryTakeNextStep(out bool isDue, out int wait)
        {
            lock (this.gate)
            {
                long now = Environment.TickCount64;
                isDue = this.due <= now;
                if (isDue)
                {
                    this.due = Never;
                }

                this.wakesAt = this.due;
                wait = this.due == Never ? Timeout.Infinite : (int)Math.Min(this.due - now, int.MaxValue);
                return !this.isDisposed;
            }
        }
    }
}
