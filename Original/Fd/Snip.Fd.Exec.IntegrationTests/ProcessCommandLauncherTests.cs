using System.Text;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>
/// Starts real child processes. git is the program run, because every machine that builds Snip has it,
/// on Windows, Linux and macOS alike.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class ProcessCommandLauncherTests
{
    private const string MissingProgram = "snip-no-such-program-4e1f";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task LaunchAsync_ProgramRuns_PassesItsOutputThroughAndReportsExitZero()
    {
        using MemoryStream output = new();
        using MemoryStream error = new();
        ProcessCommandLauncher launcher = new(output, error, writeEachCommandWhole: false);

        FdCommandOutcome outcome = await launcher.LaunchAsync(["git", "--version"], TestContext.CancellationToken);

        Assert.AreEqual(FdCommandOutcome.Exited(0), outcome);
        StringAssert.StartsWith(Encoding.UTF8.GetString(output.ToArray()), "git version ");
        Assert.AreEqual(0, error.Length);
    }

    [TestMethod]
    public async Task LaunchAsync_ProgramFails_ReportsItsExitCodeAndPassesItsErrorThrough()
    {
        using MemoryStream output = new();
        using MemoryStream error = new();
        ProcessCommandLauncher launcher = new(output, error, writeEachCommandWhole: true);

        FdCommandOutcome outcome = await launcher.LaunchAsync(["git", "--no-such-option"], TestContext.CancellationToken);

        Assert.AreEqual(FdCommandOutcome.Exited(129), outcome);
        StringAssert.Contains(Encoding.UTF8.GetString(error.ToArray()), "--no-such-option");
    }

    [TestMethod]
    public async Task LaunchAsync_WrittenWhole_TheCommandsStandardInputIsEmpty()
    {
        using MemoryStream output = new();
        ProcessCommandLauncher launcher = new(output, Stream.Null, writeEachCommandWhole: true);

        FdCommandOutcome outcome = await launcher.LaunchAsync(["git", "hash-object", "--stdin"], TestContext.CancellationToken);

        Assert.AreEqual(FdCommandOutcome.Exited(0), outcome);
        Assert.AreEqual("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", Encoding.UTF8.GetString(output.ToArray()).Trim());
    }

    [TestMethod]
    public async Task LaunchAsync_NoStreamGiven_RunsTheCommandWithThisProcesssOwn()
    {
        using MemoryStream error = new();
        ProcessCommandLauncher launcher = new(null, error, writeEachCommandWhole: false);

        FdCommandOutcome outcome = await launcher.LaunchAsync(["git", "--no-such-option"], TestContext.CancellationToken);

        Assert.AreEqual(FdCommandOutcome.Exited(129), outcome);
        StringAssert.Contains(Encoding.UTF8.GetString(error.ToArray()), "--no-such-option");
    }

    [TestMethod]
    public async Task LaunchAsync_ProgramMissing_ReportsProgramNotFound()
    {
        ProcessCommandLauncher launcher = new(Stream.Null, Stream.Null, writeEachCommandWhole: false);

        FdCommandOutcome outcome = await launcher.LaunchAsync([MissingProgram, "x"], TestContext.CancellationToken);

        Assert.AreEqual(FdCommandOutcome.ProgramNotFound(), outcome);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task LaunchAsync_Cancelled_EndsTheCommandThatStillRuns()
    {
        ProcessCommandLauncher launcher = new(Stream.Null, Stream.Null, writeEachCommandWhole: false);
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(2));
        Task<FdCommandOutcome> launch = launcher.LaunchAsync(["powershell", "-NoProfile", "-Command", "Start-Sleep 120"], cancellation.Token);

        await Assert.ThrowsAsync<OperationCanceledException>(() => launch.WaitAsync(TimeSpan.FromSeconds(60), TestContext.CancellationToken));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task LaunchAsync_FromAQuotedDirectoryOfPath_GivesTheProgramTheNameAsGiven()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip fd path ");
        try
        {
            // A copy of cmd.exe under another name, which says how it was started.
            File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), Path.Combine(directory.FullName, "tool.exe"));
            ProgramFileSystem files = ProgramFileSystem.OfThisProcess with { ReadVariable = _ => $"\"{directory.FullName}\"" };
            using MemoryStream output = new();
            ProcessCommandLauncher launcher = new(output, Stream.Null, writeEachCommandWhole: true, files);

            FdCommandOutcome outcome = await launcher.LaunchAsync(["tool", "/d", "/c", "echo %CMDCMDLINE%"], TestContext.CancellationToken);

            Assert.AreEqual(FdCommandOutcome.Exited(0), outcome);
            StringAssert.StartsWith(Encoding.UTF8.GetString(output.ToArray()), "\"tool\" /d /c ");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task FdExecRunner_ProgramMissing_WritesFdsCommandNotFoundLineAndReturnsOne()
    {
        ProcessCommandLauncher launcher = new(Stream.Null, Stream.Null, writeEachCommandWhole: true);
        StringWriter errors = new();
        FdExecRunner runner = new(launcher, new FdPlaceholderExpander(FdPathSyntax.Unix, null), errors);

        int exitCode = await runner.RunForEachResultAsync(
            [FdCommandTemplate.ForEachResult([MissingProgram])], ["./a"], 1, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.FailureExitCode, exitCode);
        Assert.AreEqual($"[fd error]: Command not found: \"{MissingProgram}\"\n", errors.ToString());
    }

    [TestMethod]
    public async Task FdExecRunner_ParallelJobsWrittenWhole_EachJobsOutputIsUnbroken()
    {
        using MemoryStream output = new();
        ProcessCommandLauncher launcher = new(output, Stream.Null, writeEachCommandWhole: true);
        FdExecRunner runner = new(launcher, new FdPlaceholderExpander(FdPathSyntax.Unix, null), new StringWriter());
        string[] paths = [.. Enumerable.Range(0, 16).Select(index => $"./{index}")];

        // git --version --build-options prints many lines; each job's lines must come out together, not mixed with another's.
        int exitCode = await runner.RunForEachResultAsync(
            [FdCommandTemplate.ForEachResult(["git", "--version", "--build-options"])], paths, 8, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.SuccessExitCode, exitCode);
        string text = Encoding.UTF8.GetString(output.ToArray());
        string[] jobs = text.Split("git version ", StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(16, jobs);
        Assert.AreEqual(1, jobs.Distinct().Count());
    }

    [TestMethod]
    public async Task FdExecRunner_BatchPastTheLimit_RunsSeveralCommandsEachWithinIt()
    {
        using MemoryStream output = new();
        ProcessCommandLauncher launcher = new(output, Stream.Null, writeEachCommandWhole: false);
        BatchCommandLineLimit limit = new(200);
        FdExecRunner runner = new(launcher, new FdPlaceholderExpander(FdPathSyntax.Unix, null), new StringWriter(), limit);
        string[] paths = [.. Enumerable.Range(0, 20).Select(index => $"./file-{index:D2}")];

        // git --version ignores further arguments, so each run prints one line.
        int exitCode = await runner.RunBatchesAsync(
            [FdCommandTemplate.ForBatch(["git", "--version"])], paths, 0, TestContext.CancellationToken);

        Assert.AreEqual(FdExecRunner.SuccessExitCode, exitCode);
        int runs = Encoding.UTF8.GetString(output.ToArray()).Split("git version ", StringSplitOptions.RemoveEmptyEntries).Length;
        Assert.IsGreaterThan(1, runs);
    }
}
