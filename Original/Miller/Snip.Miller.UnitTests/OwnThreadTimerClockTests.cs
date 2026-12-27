namespace Snip.Miller;

/// <summary>Timers that go off on a thread of their own. The waits are real: a timer of this clock is what is tested.</summary>
[TestClass]
public sealed class OwnThreadTimerClockTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromMilliseconds(20);

    private static readonly TimeSpan Later = TimeSpan.FromMilliseconds(500);

    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim wentOff = new(initialCount: 0);
    private bool wasOnThePool;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Timer_GoesOff_OnAThreadThatIsNotThePools()
    {
        using ITimer timer = this.Create(Soon);

        Assert.IsTrue(this.Waits(Long));
        Assert.IsFalse(this.wasOnThePool);
    }

    [TestMethod]
    public void Change_EarlierThanItWouldWake_GoesOffThen()
    {
        using ITimer timer = this.Create(TimeSpan.FromHours(1));

        Assert.IsTrue(timer.Change(Soon, Timeout.InfiniteTimeSpan));

        Assert.IsTrue(this.Waits(Long));
    }

    [TestMethod]
    public void Change_Later_GoesOffOnceAndNotBefore()
    {
        using ITimer timer = this.Create(Later);
        long start = Environment.TickCount64;

        timer.Change(Later * 2, Timeout.InfiniteTimeSpan);

        Assert.IsTrue(this.Waits(Long));
        Assert.IsGreaterThanOrEqualTo(Later.TotalMilliseconds * 1.5, Environment.TickCount64 - start);
        Assert.IsFalse(this.Waits(Later));
    }

    [TestMethod]
    public void Change_ToNever_DoesNotGoOff()
    {
        using ITimer timer = this.Create(Later);

        timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        Assert.IsFalse(this.Waits(Later * 2));
    }

    [TestMethod]
    public void Change_WithAPeriod_IsNotSupported()
    {
        using ITimer timer = this.Create(Timeout.InfiniteTimeSpan);

        Assert.ThrowsExactly<NotSupportedException>(() => timer.Change(Soon, Soon));
    }

    [TestMethod]
    public async Task Change_Disposed_IsRefused()
    {
        ITimer timer = this.Create(Later);

        await timer.DisposeAsync();
        timer.Dispose();

        Assert.IsFalse(timer.Change(Soon, Timeout.InfiniteTimeSpan));
        Assert.IsFalse(this.Waits(Later * 2));
    }

    private ITimer Create(TimeSpan dueTime) => OwnThreadTimerClock.Instance.CreateTimer(
        _ =>
        {
            this.wasOnThePool = Thread.CurrentThread.IsThreadPoolThread;
            this.wentOff.Release();
        },
        null,
        dueTime,
        Timeout.InfiniteTimeSpan);

    private bool Waits(TimeSpan atMost) => this.wentOff.Wait(atMost, this.TestContext.CancellationToken);
}
