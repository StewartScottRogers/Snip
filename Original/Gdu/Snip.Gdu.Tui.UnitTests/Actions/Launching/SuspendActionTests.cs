namespace Snip.Gdu.Tui.Actions.Launching;

[TestClass]
public sealed class SuspendActionTests
{
    [TestMethod]
    public void Run_OffWindows_StopsOnlyWhileTheTerminalIsGivenBack()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t");
        FakeJobControl jobControl = new(() => session.IsTerminalLent);

        session.Run(new SuspendAction(jobControl));

        Assert.AreSequenceEqual([true], jobControl.WasLentAtEachStop);
        Assert.IsFalse(session.IsTerminalLent);
        Assert.DoesNotContain("Error", session.Shown());
    }

    [TestMethod]
    public void Run_OnWindows_DoesNothing()
    {
        LaunchingSession session = new(isWindows: true);
        FakeJobControl jobControl = new(() => session.IsTerminalLent);

        session.Run(new SuspendAction(jobControl));

        Assert.IsEmpty(jobControl.WasLentAtEachStop);
        Assert.AreEqual(0, session.TimesLent);
    }

    [TestMethod]
    public void Run_StopFails_ShowsWhy()
    {
        LaunchingSession session = new LaunchingSession(isWindows: false).Showing("/work/t");

        session.Run(new SuspendAction(new FakeJobControl(() => true) { Failure = "operation not permitted" }));

        Assert.Contains("Error sending STOP signal: operation not permitted", session.Shown());
    }

    private sealed class FakeJobControl(Func<bool> isTerminalLent) : IJobControl
    {
        public string? Failure { get; init; }

        public List<bool> WasLentAtEachStop { get; } = [];

        public string? Stop()
        {
            WasLentAtEachStop.Add(isTerminalLent());
            return Failure;
        }
    }
}
