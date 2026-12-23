namespace Snip.Fzf.Process.Running;

/// <summary>Which processes a kill may reach, against a fake system.</summary>
[TestClass]
public sealed class UnixProcessGroupTests
{
    private const int Leader = 4321;

    [TestMethod]
    public void Kill_ChildNotReaped_KillsItsGroup()
    {
        FakeProcessCalls calls = new();

        new UnixProcessGroup(Leader, calls).Kill();

        Assert.AreSequenceEqual([Leader], calls.KilledGroups);
    }

    [TestMethod]
    public void Kill_AfterReap_SignalsNothingSinceTheIdMayBeAnotherProcessNow()
    {
        FakeProcessCalls calls = new();
        UnixProcessGroup group = new(Leader, calls);
        _ = group.Reap();

        // The system has given the ID to a new child of this process.
        calls.HasChild = true;
        group.Kill();

        Assert.IsEmpty(calls.KilledGroups);
    }

    [TestMethod]
    public void Kill_ChildReapedBySomethingElse_SignalsNothing()
    {
        FakeProcessCalls calls = new() { HasChild = false };

        new UnixProcessGroup(Leader, calls).Kill();

        Assert.IsEmpty(calls.KilledGroups);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(-Leader)]
    [DataRow(FakeProcessCalls.OwnGroup)]
    public void Kill_IdOfOwnGroupInitOrEveryProcess_SignalsNothing(int leader)
    {
        FakeProcessCalls calls = new();

        new UnixProcessGroup(leader, calls).Kill();

        Assert.IsEmpty(calls.KilledGroups);
    }

    [TestMethod]
    public void Reap_Twice_ReapsOnceAndReturnsTheSameExitCode()
    {
        FakeProcessCalls calls = new();
        UnixProcessGroup group = new(Leader, calls);

        int? first = group.Reap();
        int? second = group.Reap();

        Assert.AreEqual(FakeProcessCalls.ExitCode, first);
        Assert.AreEqual(FakeProcessCalls.ExitCode, second);
        Assert.AreEqual(1, calls.ReapCount);
    }

    private sealed class FakeProcessCalls : IUnixProcessCalls
    {
        public const int OwnGroup = 777;
        public const int ExitCode = 3;

        public List<int> KilledGroups { get; } = [];

        public bool HasChild { get; set; } = true;

        public int ReapCount { get; private set; }

        public int OwnProcessGroup() => OwnGroup;

        public bool IsChild(int processId) => HasChild;

        public void WaitForExit(int processId) => throw new NotSupportedException();

        public int? Reap(int processId)
        {
            ReapCount++;
            HasChild = false;
            return ExitCode;
        }

        public void KillGroup(int processGroup) => KilledGroups.Add(processGroup);
    }
}
