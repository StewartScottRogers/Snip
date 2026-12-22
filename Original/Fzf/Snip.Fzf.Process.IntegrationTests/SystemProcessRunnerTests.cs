using System.Globalization;
using System.Text;
using Snip.Fzf.Process.Running;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.IntegrationTests;

// The processes are found through /proc, so these run on Linux.
[TestClass]
[OSCondition(OperatingSystems.Linux)]
public sealed class SystemProcessRunnerTests
{
    private const string VariableName = "SNIP_FZF_PROCESS_TEST";
    private const int TimeLimitInMilliseconds = 60_000;

    public TestContext TestContext { get; set; } = null!;

    // fzf 0.76.0 ends every one of these sleeps with the preview; in the second the shell has exited by then.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(TimeLimitInMilliseconds, CooperativeCancellation = true)]
    [DataRow("sleep 985 & echo x; sleep 985", 2, false)]
    [DataRow("sleep 985 & echo x", 1, true)]
    [DataRow("(sleep 985 & sleep 985 & echo x) & exit 0", 2, true)]
    public async Task RunAsync_Cancelled_KillsTheGroupAndNoNeighbour(string script, int sleeps, bool shellHasExited)
    {
        string own = NewVariable();
        string neighbour = NewVariable();
        using CancellationTokenSource cancelNeighbour = new();
        using CancellationTokenSource cancel = new();
        using ChildProcess unrelated = ChildProcess.Start("sleep", "985");
        Task<FzfProcessResult> neighbourRun = new SystemProcessRunner().RunAsync(Request("sleep 985 & echo x", neighbour), cancelNeighbour.Token);
        try
        {
            await LinuxProcesses.WaitForSleepsAsync(neighbour, 1, isAll: true, TestContext.CancellationToken);
            Task<FzfProcessResult> run = new SystemProcessRunner().RunAsync(Request(script, own), cancel.Token);
            await LinuxProcesses.WaitForSleepsAsync(own, sleeps, isAll: shellHasExited, TestContext.CancellationToken);

            await cancel.CancelAsync();

            await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => run);
            await LinuxProcesses.WaitForSleepsAsync(own, 0, isAll: true, TestContext.CancellationToken);
            Assert.HasCount(1, LinuxProcesses.RunningWith(neighbour));
            Assert.IsFalse(neighbourRun.IsCompleted);
            Assert.IsFalse(unrelated.HasExited);
        }
        finally
        {
            await cancelNeighbour.CancelAsync();
            unrelated.Kill();
        }

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => neighbourRun);
        await LinuxProcesses.WaitForSleepsAsync(neighbour, 0, isAll: true, TestContext.CancellationToken);
    }

    // The child is reaped, and only then may the system give its ID to another process.
    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(TimeLimitInMilliseconds, CooperativeCancellation = true)]
    public async Task RunAsync_CancelledAfterItEnded_LeavesWhatRunsOn()
    {
        string own = NewVariable();
        using CancellationTokenSource cancel = new();

        FzfProcessResult result = await new SystemProcessRunner().RunAsync(Request("sleep 985 >/dev/null 2>&1 & echo $$", own), cancel.Token);
        await cancel.CancelAsync();

        int shell = int.Parse(Encoding.UTF8.GetString(result.StandardOutput.Span), CultureInfo.InvariantCulture);
        Assert.IsFalse(LinuxProcesses.Exists(shell));
        (int id, string name) = Assert.ContainsSingle(LinuxProcesses.RunningWith(own));
        using ChildProcess left = ChildProcess.GetProcessById(id);
        left.Kill();
        Assert.AreEqual("sleep", name);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(TimeLimitInMilliseconds, CooperativeCancellation = true)]
    public async Task RunAsync_OwnGroup_PassesStreamsVariablesAndExitCode()
    {
        string own = NewVariable();
        string script = "cat; echo \"$" + VariableName + "\"; echo é >&2; grep SigIgn /proc/self/status; cut -d' ' -f5 /proc/$$/stat; echo $$; exit 3";
        FzfProcessRequest request = Request(script, own) with { StandardInputMode = FzfInputMode.Bytes, StandardInput = "in\n"u8.ToArray() };

        FzfProcessResult result = await new SystemProcessRunner().RunAsync(request, TestContext.CancellationToken);

        string[] lines = Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n');
        Assert.AreEqual(3, result.ExitCode);
        Assert.AreEqual("é\n", Encoding.UTF8.GetString(result.StandardError.Span));
        Assert.AreEqual("in", lines[0]);
        Assert.AreEqual(own, VariableName + "=" + lines[1]);
        Assert.AreEqual("SigIgn:\t0000000000000000", lines[2]);
        Assert.AreEqual(lines[4], lines[3], "The shell leads a process group of its own.");
    }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(TimeLimitInMilliseconds, CooperativeCancellation = true)]
    public async Task RunAsync_ChildEndedByASignal_Returns128AndTheSignal()
    {
        FzfProcessResult result = await new SystemProcessRunner().RunAsync(Request("kill -9 $$", NewVariable()), TestContext.CancellationToken);

        Assert.AreEqual(137, result.ExitCode);
    }

    private static string NewVariable() => $"{VariableName}={Guid.NewGuid():N}";

    private static FzfProcessRequest Request(string script, string variable) =>
        new(new FzfCommandLine("sh", ["-c", script], null, NewProcessGroup: true))
        {
            Environment = [KeyValuePair.Create(VariableName, variable[(VariableName.Length + 1)..])],
        };
}
