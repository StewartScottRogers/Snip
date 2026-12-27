using System.Collections.Concurrent;
using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

[TestClass]
public sealed class FdExecWiringTests
{
    private static readonly string Separator = Path.DirectorySeparatorChar.ToString();
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-exec-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(root, "sub"));
        File.WriteAllText(Path.Join(root, "a.cs"), "a");
        File.WriteAllText(Path.Join(root, "sub", "b.cs"), "b");
        File.WriteAllText(Path.Join(root, "c.txt"), "c");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void Run_WithExec_RunsTheCommandForEachResultWithItsDotSlashPathAppended()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, string output, string error) = Run(launcher, "-e", "cs", "-x", "echo");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(string.Empty, error);
        CollectionAssert.AreEquivalent(new[] { "echo ./a.cs", $"echo ./sub{Separator}b.cs" }, launcher.CommandLines());
    }

    [TestMethod]
    public void Run_WithExecPlaceholders_ExpandsEachForTheResult()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, _, _) = Run(launcher, "-e", "cs", "-x", "echo", "{}", "{/}", "{//}", "{.}", "{/.}", ";", ".", "sub");

        Assert.AreEqual(0, exitCode);
        CollectionAssert.AreEqual(new[] { $"echo sub{Separator}b.cs b.cs sub sub{Separator}b b" }, launcher.CommandLines());
    }

    [TestMethod]
    [DataRow("-x")]
    [DataRow("-X")]
    public void Run_WithACommandForACallersOwnWriters_GivesThemTextForWhatItWrites(string option)
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System, _ => null, () => false, launcher.Create);
        FdCommand command = new(search, () => root);

        _ = command.Run(new SnipInvocation(["-e", "txt", option, "echo"], TextReader.Null, output, error, CancellationToken.None));
        launcher.Output.Write([0x61, 0xFF]);
        launcher.Error.Write([0xFE, 0x62]);

        Assert.AreEqual("a\uFFFD", output.ToString());
        Assert.AreEqual("\uFFFDb", error.ToString());
    }

    [TestMethod]
    public void Run_WithExecAndOneThread_PassesOutputThroughAsItArrives()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-j", "1", "-e", "cs", "-x", "echo");

        Assert.IsFalse(launcher.WritesEachCommandWhole);
    }

    [TestMethod]
    public void Run_WithExecAndTwoThreads_WritesEachCommandsOutputWhole()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-j", "2", "-e", "cs", "-x", "echo");

        Assert.IsTrue(launcher.WritesEachCommandWhole);
    }

    [TestMethod]
    public void Run_WithExecAndNoThreadsOption_UsesOneThreadPerLogicalCpu()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-e", "cs", "-x", "echo");

        Assert.AreEqual(Environment.ProcessorCount > 1, launcher.WritesEachCommandWhole);
    }

    [TestMethod]
    public void Run_WithExecWhoseCommandFails_ExitsOne()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(3));

        (int exitCode, _, _) = Run(launcher, "-e", "cs", "-x", "false");

        Assert.AreEqual(1, exitCode);
        Assert.HasCount(2, launcher.CommandLines());
    }

    [TestMethod]
    public void Run_WithExecWhoseProgramIsMissing_ReportsItForEachResultAndExitsOne()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.ProgramNotFound());

        (int exitCode, _, string error) = Run(launcher, "-e", "cs", "-x", "nosuchprog");

        Assert.AreEqual(1, exitCode);
        string line = "[fd error]: Command not found: \"nosuchprog\"\n";
        Assert.AreEqual(line + line, error);
    }

    [TestMethod]
    public void Run_WithExecAndAbsolutePath_HandsTheCommandAbsolutePaths()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-a", "-e", "txt", "-x", "echo");

        IReadOnlyList<string> commandLine = launcher.Launched.Single();
        Assert.IsTrue(Path.IsPathFullyQualified(commandLine[1]), commandLine[1]);
        StringAssert.EndsWith(commandLine[1], Separator + "c.txt");
    }

    [TestMethod]
    public void Run_WithExecOnADirectory_HandsItsPathWithoutATrailingSeparator()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-t", "d", "-x", "echo");

        CollectionAssert.AreEqual(new[] { "echo ./sub" }, launcher.CommandLines());
    }

    [TestMethod]
    public void Run_WithExecAndNoMatch_RunsNothingAndExitsZero()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.ProgramNotFound());

        (int exitCode, string output, string error) = Run(launcher, "-e", "zz", "-x", "nosuchprog");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output + error);
        Assert.IsEmpty(launcher.Launched);
    }

    [TestMethod]
    public void Run_WithExecAndExecBatch_GivesClapsConflictErrorAndRunsNothing()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, _, string error) = Run(launcher, "-e", "txt", "-x", "each", ";", "-X", "batch");

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(error, "error: the argument '--exec <cmd>...' cannot be used with '--exec-batch <cmd>...'\n");
        Assert.IsEmpty(launcher.Launched);
    }

    [TestMethod]
    public void Run_WithExecBatch_RunsTheCommandOnceWithEveryResult()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, string output, _) = Run(launcher, "-e", "cs", "-X", "echo");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.IsFalse(launcher.WritesEachCommandWhole);
        IReadOnlyList<string> commandLine = launcher.Launched.Single();
        Assert.AreEqual("echo", commandLine[0]);
        CollectionAssert.AreEquivalent(new[] { "./a.cs", $"./sub{Separator}b.cs" }, commandLine.Skip(1).ToArray());
    }

    [TestMethod]
    public void Run_WithExecBatchAndBatchSizeOne_RunsTheCommandOncePerResult()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "-e", "cs", "--batch-size", "1", "-X", "echo");

        Assert.HasCount(2, launcher.Launched);
    }

    [TestMethod]
    public void Run_WithExecBatchWhoseCommandFails_ExitsOne()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(1));

        (int exitCode, _, _) = Run(launcher, "-e", "cs", "-X", "false");

        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_WithExecBatchStartingWithAPlaceholder_PrintsFdsUsageErrorAndExitsTwo()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, string output, string error) = Run(launcher, "-X", "{}", ";", "no-such-dir");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            "error: First argument of --exec-batch must be a fixed executable, not a placeholder\n\nUsage: fd [OPTIONS] [pattern] [path]...\n\nFor more information, try '--help'.\n",
            error);
        Assert.IsEmpty(launcher.Launched);
    }

    [TestMethod]
    public void Run_WithExecBatchHoldingTwoPlaceholders_PrintsFdsUsageErrorAndExitsTwo()
    {
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        (int exitCode, _, string error) = Run(launcher, "-X", "echo", "{}", "{}");

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(error, "error: Only one placeholder allowed for batch commands\n\nUsage: fd ");
    }

    [TestMethod]
    [DataRow("-x")]
    [DataRow("-X")]
    public void Run_WithACommandOnNamesStartingWithADash_HandsThemOverWithTheirDotSlash(string option)
    {
        // fd 10.5.2 on the same names: none reaches the command as something it could take for an option.
        AddDashNames();
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "^-|^q$", option, "echo");

        string[] handedOver = [.. launcher.Launched.SelectMany(commandLine => commandLine.Skip(1))];
        CollectionAssert.AreEquivalent(new[] { "./-", $"./-{Separator}q", "./-f.txt" }, handedOver);
    }

    [TestMethod]
    [DataRow("-x")]
    [DataRow("-X")]
    public void Run_WithACommandOnTheSearchPathDash_HandsPathsOverWithADotAndTheNativeSeparator(string option)
    {
        AddDashNames();
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, ".", "-", option, "echo", "{}");

        CollectionAssert.AreEqual(new[] { $"echo .{Separator}-{Separator}q" }, launcher.CommandLines());
    }

    [TestMethod]
    [DataRow("{}", "./-f.txt")]
    [DataRow("{//}", ".")]
    [DataRow("{/}", "-f.txt")]
    [DataRow("{.}", "-f")]
    [DataRow("{/.}", "-f")]
    public void Run_WithAPlaceholderForANameStartingWithADash_GivesTheTextFdGives(string placeholder, string expected)
    {
        // fd 10.5.2 itself gives {/}, {.} and {/.} without "./".
        AddDashNames();
        RecordingLauncher launcher = new(FdCommandOutcome.Exited(0));

        _ = Run(launcher, "^-f", "-x", "echo", placeholder);
        _ = Run(launcher, "^-f", "-X", "echo", placeholder);

        CollectionAssert.AreEqual(new[] { "echo " + expected, "echo " + expected }, launcher.CommandLines());
    }

    private void AddDashNames()
    {
        Directory.CreateDirectory(Path.Join(root, "-"));
        File.WriteAllText(Path.Join(root, "-", "q"), string.Empty);
        File.WriteAllText(Path.Join(root, "-f.txt"), string.Empty);
    }

    [TestMethod]
    public void AiHelp_ListsExecAndExecBatch()
    {
        string help = new FdCommand().AiHelp;

        StringAssert.Contains(help, "`-x`, `--exec <cmd> [args]... [;]`");
        StringAssert.Contains(help, "`-X`, `--exec-batch <cmd> [args]... [;]`");
        StringAssert.Contains(help, "`--batch-size <size>`");
    }

    [TestMethod]
    public void LaunchProcesses_CreatesAProcessLauncher()
    {
        IFdCommandLauncher launcher = FdSearch.LaunchProcesses(Stream.Null, Stream.Null, true, null);

        Assert.IsInstanceOfType<ProcessCommandLauncher>(launcher);
    }

    private (int ExitCode, string Output, string Error) Run(RecordingLauncher launcher, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System, _ => null, () => false, launcher.Create);
        FdCommand command = new(search, () => root);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Records each command line it is asked to run and answers every one with the same outcome.</summary>
    private sealed class RecordingLauncher(FdCommandOutcome outcome) : IFdCommandLauncher
    {
        private readonly ConcurrentQueue<IReadOnlyList<string>> launched = new();

        public IReadOnlyList<IReadOnlyList<string>> Launched => [.. launched];

        public bool WritesEachCommandWhole { get; private set; }

        public string[] CommandLines() => [.. launched.Select(commandLine => string.Join(' ', commandLine))];

        public Stream Output { get; private set; } = Stream.Null;

        public Stream Error { get; private set; } = Stream.Null;

        public IFdCommandLauncher Create(Stream? output, Stream? error, bool writeEachCommandWhole, string? childDirectory)
        {
            (Output, Error) = (output!, error!);
            WritesEachCommandWhole = writeEachCommandWhole;
            return this;
        }

        public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
        {
            launched.Enqueue(commandLine);
            return Task.FromResult(outcome);
        }
    }
}
