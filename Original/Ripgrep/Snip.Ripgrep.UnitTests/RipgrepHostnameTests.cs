using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>Pins how <see cref="RipgrepHostname"/> finds <c>{host}</c> from <c>--hostname-bin</c>, through a fake child-process starter.</summary>
[TestClass]
public sealed class RipgrepHostnameTests
{
    private static readonly ExecutableResolver AsGiven = new(isWindows: false, null, _ => true);

    [TestMethod]
    public void Find_WithoutProgram_ReturnsTheSystemHostname()
    {
        FakeStarter starter = new("ignored");

        string host = new RipgrepHostname(starter, AsGiven, () => "system").Find(null);

        Assert.AreEqual("system", host);
        Assert.IsEmpty(starter.Started);
    }

    [TestMethod]
    public void Find_ProgramPrintsAName_RunsItWithoutArgumentsAndTrimsItsOutput()
    {
        FakeStarter starter = new("  box.example \r\n");

        string host = new RipgrepHostname(starter, AsGiven, () => "system").Find("my-hostname");

        Assert.AreEqual("box.example", host);
        Assert.HasCount(1, starter.Started);
        Assert.AreEqual("my-hostname", starter.Started[0].Program);
        Assert.IsEmpty(starter.Started[0].Arguments);
        Assert.IsTrue(starter.Process!.Waited);
        Assert.IsTrue(starter.Process.Disposed);
    }

    [TestMethod]
    public void Find_ProgramFailsOrPrintsNothingUseful_FallsBackToTheSystemHostname()
    {
        Assert.AreEqual("system", new RipgrepHostname(new FakeStarter(" \n"), AsGiven, () => "system").Find("p"));
        Assert.AreEqual("system", new RipgrepHostname(new FakeStarter("box", exitCode: 1), AsGiven, () => "system").Find("p"));
        Assert.AreEqual("system", new RipgrepHostname(new FakeStarter(null), AsGiven, () => "system").Find("p"));
        Assert.AreEqual("system", new RipgrepHostname(new FakeStarter("box") { InvalidUtf8 = true }, AsGiven, () => "system").Find("p"));
    }

    [TestMethod]
    public void Find_ProgramNotFound_FallsBackWithoutStartingAnything()
    {
        FakeStarter starter = new("box");
        ExecutableResolver windowsWithoutPath = new(isWindows: true, null, _ => true);

        string host = new RipgrepHostname(starter, windowsWithoutPath, () => "system").Find("hostname");

        Assert.AreEqual("system", host);
        Assert.IsEmpty(starter.Started);
    }

    [TestMethod]
    public void ForCurrentProcess_BuildsAFinder() => Assert.IsNotNull(RipgrepHostname.ForCurrentProcess());

    /// <summary>Hands back one process printing <c>output</c>; a null output means the program cannot start.</summary>
    private sealed class FakeStarter(string? output, int exitCode = 0) : IChildProcessStarter
    {
        public List<ChildProcessCommand> Started { get; } = [];

        public bool InvalidUtf8 { get; init; }

        public FakeProcess? Process { get; private set; }

        public IChildProcess Start(ChildProcessCommand command)
        {
            Started.Add(command);
            if (output is null)
            {
                throw new ChildProcessStartException("No such file or directory (os error 2)");
            }

            byte[] bytes = InvalidUtf8 ? [0x62, 0xFF] : System.Text.Encoding.UTF8.GetBytes(output);
            Process = new FakeProcess(bytes, exitCode);
            return Process;
        }
    }

    private sealed class FakeProcess(byte[] output, int exitCode) : IChildProcess
    {
        public Stream StandardOutput { get; } = new MemoryStream(output);

        public bool Waited { get; private set; }

        public bool Disposed { get; private set; }

        public int CloseOutputAndWaitForExit()
        {
            Waited = true;
            return exitCode;
        }

        public byte[] ReadStandardError() => [];

        public void Dispose() => Disposed = true;
    }
}
