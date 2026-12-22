namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderTimerTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    [TestMethod]
    public async Task Stop_WithAStepQueued_RunsNothing()
    {
        ManualClock clock = new();
        FzfFinderWork work = new();
        int runs = 0;
        using FzfFinderTimer timer = new(work, clock, _ => Count(ref runs));
        timer.StartOnce(Second);
        clock.Advance(Second);

        timer.Stop();
        await work.RunWaitingAsync(() => false, CancellationToken.None);

        Assert.AreEqual(0, runs);
        Assert.IsFalse(timer.IsRunning);
    }

    [TestMethod]
    public async Task StartRepeating_WhenTheLoopIsBusy_QueuesOneStep()
    {
        ManualClock clock = new();
        FzfFinderWork work = new();
        int runs = 0;
        using FzfFinderTimer timer = new(work, clock, _ => Count(ref runs));
        timer.StartRepeating(Second);
        clock.Advance(Second);
        clock.Advance(Second);

        await work.RunWaitingAsync(() => false, CancellationToken.None);

        Assert.AreEqual(1, runs);
        Assert.IsTrue(timer.IsRunning);
    }

    private static ValueTask Count(ref int runs)
    {
        runs++;
        return ValueTask.CompletedTask;
    }
}
