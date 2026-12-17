namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdExecRunnerTests
{
    private static readonly FdPlaceholderExpander Expander = new(FdPathSyntax.Unix, null);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunForEachResultAsync_EveryCommandSucceeds_ReturnsZeroAndRunsEachPath()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));
        FdExecRunner runner = new(launcher, Expander, new StringWriter());

        int exitCode = await runner.RunForEachResultAsync([Command("echo X")], ["./a", "./b"], 4, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.SuccessExitCode, exitCode);
        CollectionAssert.AreEquivalent(new[] { "echo X ./a", "echo X ./b" }, Launched(launcher));
    }

    [TestMethod]
    public async Task RunForEachResultAsync_FirstCommandFails_SkipsTheRestForThatPathAndReturnsOne()
    {
        RecordingCommandLauncher launcher = new(line => FdCommandOutcome.Exited(line[0] == "fail" ? 3 : 0));
        FdExecRunner runner = new(launcher, Expander, new StringWriter());

        int exitCode = await runner.RunForEachResultAsync([Command("fail"), Command("echo two")], ["./a"], 1, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.FailureExitCode, exitCode);
        CollectionAssert.AreEqual(new[] { "fail ./a" }, Launched(launcher));
    }

    [TestMethod]
    public async Task RunForEachResultAsync_ProgramNotFound_WritesFdsErrorAndReturnsOne()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.ProgramNotFound());
        StringWriter errors = new();
        FdExecRunner runner = new(launcher, Expander, errors);

        int exitCode = await runner.RunForEachResultAsync([Command("nosuchprog")], ["./a"], 1, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.FailureExitCode, exitCode);
        Assert.AreEqual("[fd error]: Command not found: \"nosuchprog\"" + Environment.NewLine, errors.ToString());
    }

    [TestMethod]
    public async Task RunBatchesAsync_LaunchFails_WritesFdsErrorAndReturnsOne()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.LaunchFailed("bad image"));
        StringWriter errors = new();
        FdExecRunner runner = new(launcher, Expander, errors);

        int exitCode = await runner.RunBatchesAsync([Batch("prog")], ["./a"], 0, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.FailureExitCode, exitCode);
        Assert.AreEqual("[fd error]: Problem while executing command: bad image" + Environment.NewLine, errors.ToString());
    }

    [TestMethod]
    public async Task RunBatchesAsync_NoBatchSize_RunsEachCommandOnceWithEveryPath()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));
        FdExecRunner runner = new(launcher, Expander, new StringWriter());

        int exitCode = await runner.RunBatchesAsync([Batch("echo B")], ["./x", "./y", "./z"], 0, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.SuccessExitCode, exitCode);
        CollectionAssert.AreEqual(new[] { "echo B ./x ./y ./z" }, Launched(launcher));
    }

    [TestMethod]
    public async Task RunBatchesAsync_BatchSizeAndAFailure_RunsEveryCommandForEachBatchInOrderAndReturnsOne()
    {
        RecordingCommandLauncher launcher = new(line => FdCommandOutcome.Exited(line[0] == "fail" ? 3 : 0));
        FdExecRunner runner = new(launcher, Expander, new StringWriter());

        int exitCode = await runner.RunBatchesAsync([Batch("fail"), Batch("echo two")], ["./x", "./y", "./z"], 2, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.FailureExitCode, exitCode);
        CollectionAssert.AreEqual(
            new[] { "fail ./x ./y", "echo two ./x ./y", "fail ./z", "echo two ./z" },
            Launched(launcher));
    }

    [TestMethod]
    public async Task RunBatchesAsync_NoPaths_RunsNothingAndReturnsZero()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));
        FdExecRunner runner = new(launcher, Expander, new StringWriter());

        int exitCode = await runner.RunBatchesAsync([Batch("echo")], [], 0, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.SuccessExitCode, exitCode);
        Assert.IsEmpty(launcher.Launched);
    }

    [TestMethod]
    public void Constructor_NullArgument_Throws()
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));

        Assert.ThrowsExactly<ArgumentNullException>(() => new FdExecRunner(null!, Expander, new StringWriter()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FdExecRunner(launcher, null!, new StringWriter()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FdExecRunner(launcher, Expander, null!));
    }

    [TestMethod]
    public async Task RunForEachResultAsync_BadArgument_Throws()
    {
        FdExecRunner runner = new(new RecordingCommandLauncher(_ => FdCommandOutcome.Exited(0)), Expander, new StringWriter());
        CancellationToken token = TestContext.CancellationToken;

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => runner.RunForEachResultAsync(null!, [], 1, token));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => runner.RunForEachResultAsync([], null!, 1, token));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => runner.RunForEachResultAsync([], [], 0, token));
    }

    [TestMethod]
    public async Task RunBatchesAsync_BadArgument_Throws()
    {
        FdExecRunner runner = new(new RecordingCommandLauncher(_ => FdCommandOutcome.Exited(0)), Expander, new StringWriter());
        CancellationToken token = TestContext.CancellationToken;

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => runner.RunBatchesAsync(null!, [], 0, token));
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => runner.RunBatchesAsync([], null!, 0, token));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => runner.RunBatchesAsync([], [], -1, token));
    }

    private static FdCommandTemplate Command(string commandLine) => FdCommandTemplate.ForEachResult(commandLine.Split(' '));

    private static FdCommandTemplate Batch(string commandLine) => FdCommandTemplate.ForBatch(commandLine.Split(' '));

    private static string[] Launched(RecordingCommandLauncher launcher) => [.. launcher.Launched];
}
