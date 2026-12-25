using System.IO.Pipelines;
using System.Text;
using System.Threading.Channels;
using Snip.Command.Abstractions;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf;

/// <summary>
/// Where <c>snip fuzzy -f</c> takes its candidates from. The expected answers were measured on fzf 0.76.0 (2026-12-23), on Linux
/// with <c>/bin/sh</c>, a terminal as standard input given by <c>script</c>; the shells of Windows were measured there.
/// </summary>
[TestClass]
public sealed class FzfFilterModeTests
{
    private const string Input = "x-stdin\ny\n";

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [DataRow("reload")]
    [DataRow("reload-sync")]
    public void Run_AReloadBoundToStart_IsFilteredAndStandardInputIsLeftUnread(string action)
    {
        ScriptedFinderSystem machine = Printing("x1\ny\n");

        (int exitCode, string output, string error) = Run(machine, new UnreadableInput(), "-f", "x", $"--bind=start:{action}:list");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x1\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("sh -c list", CommandLineOf(machine));
        Assert.AreEqual(0, machine.Openings);
    }

    [TestMethod]
    [DataRow("start:reload(one)+reload(two)", null, "two")]
    [DataRow("start:reload-sync(one)+down+reload(two)+up", null, "two")]
    [DataRow("start:reload(one)", "start:reload-sync(two)", "two")]
    [DataRow("start:reload(one)", "start:+down", "one")]
    public void Run_SeveralActionsOnStart_RunOnlyTheLastReload(string first, string? second, string expected)
    {
        ScriptedFinderSystem machine = Printing("x1\n");

        (int exitCode, string output, _) = Run(machine, new UnreadableInput(), ["-f", "x", "--bind", first, .. second is null ? Array.Empty<string>() : ["--bind", second]]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x1\n", output);
        Assert.AreEqual($"sh -c {expected}", CommandLineOf(machine));
    }

    [TestMethod]
    [DataRow("start:reload()")]
    [DataRow("start:reload(one)+reload()")]
    [DataRow("load:reload(one)")]
    [DataRow("start:down")]
    public void Run_NoCommandToReloadAtStart_ReadsStandardInput(string binding)
    {
        ScriptedFinderSystem machine = Printing("x1\n");

        (int exitCode, string output, _) = machine.Run(Input, "-f", "x", "--bind", binding);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x-stdin\n", output);
        Assert.IsEmpty(machine.Commands.Requests);
    }

    [TestMethod]
    public void Run_ALaterBindingOfStart_ReplacesTheReload()
    {
        ScriptedFinderSystem machine = Printing("x1\n");

        (_, string output, _) = machine.Run(Input, "-f", "x", "--bind=start:reload(one)", "--bind=start:down");

        Assert.AreEqual("x-stdin\n", output);
        Assert.IsEmpty(machine.Commands.Requests);
    }

    [TestMethod]
    public void Run_PlaceholdersInTheReload_ReachTheShellAsWrittenWithNeitherQueryNorVariables()
    {
        const string Command = "echo x {q} {} {+} {n} {f} {fzf:query}";
        ScriptedFinderSystem machine = Printing("x {q}\n");

        (int exitCode, string output, _) = machine.Run("$(touch bad)\n", "-f", "x", "-q", "$(touch bad)", "--bind", "start:reload:" + Command);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x {q}\n", output);
        FzfProcessRequest request = machine.Commands.Requests.Single();
        Assert.AreEqual("sh -c " + Command, CommandLineOf(machine));
        Assert.IsEmpty(request.Environment);
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.IsTrue(request.CommandLine.NewProcessGroup);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardError);
    }

    [TestMethod]
    [DataRow(3, "x1\n", 0, "x1\n", DisplayName = "fails after printing")]
    [DataRow(3, "", 1, "", DisplayName = "fails and prints nothing")]
    [DataRow(0, "", 1, "", DisplayName = "prints nothing")]
    [DataRow(0, "y\n", 1, "", DisplayName = "prints nothing that matches")]
    [DataRow(0, "x1\nx2", 0, "x1\nx2\n", DisplayName = "no newline at the end")]
    public void Run_WhateverTheReloadExitsWith_FiltersWhatItPrinted(int commandExitCode, string printed, int expectedExitCode, string expected)
    {
        ScriptedFinderSystem machine = new();
        machine.Commands.Respond(FzfProcessResult.Exited(commandExitCode, printed));

        (int exitCode, string output, string error) = machine.Run(Input, "-f", "x", "--bind=start:reload:list");

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_AReloadWhoseShellCannotStart_MatchesNothingAndSaysNothing()
    {
        ScriptedFinderSystem machine = new();
        machine.Commands.Respond(FzfProcessResult.NotStarted("no shell"));

        (int exitCode, string output, string error) = machine.Run(Input, "-f", "x", "--print-query", "--bind=start:reload:list");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("x\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("x1\na\0y\0x2", "--read0", "x2\nx1\na\n")]
    [DataRow("x1\nx2\n", "--read0", "x1\nx2\n\n")]
    [DataRow("x1\nx2\nx3\n", "--tac", "x3\nx2\nx1\n")]
    [DataRow("xaa\ny\nx\n", "--no-sort", "xaa\nx\n")]
    [DataRow("x1\0x2\0", "--read0 --tac", "x2\nx1\n")]
    [DataRow("x1\nx2\nx3\n", "--header-lines=1 --tail=2", "x2\nx3\n")]
    public void Run_InputOptions_ApplyToTheReload(string printed, string options, string expected)
    {
        ScriptedFinderSystem machine = Printing(printed);

        (int exitCode, string output, _) = machine.Run(Input, ["-f", "x", "--bind=start:reload:list", .. options.Split(' ')]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("--bind=start:reload(list)", "--nope", "unknown option: --nope\n")]
    [DataRow("--bind=start:reload(list", "-i", "unknown action: reload(list\n")]
    public void Run_OptionError_ExitsTwoWithoutRunningTheReload(string binding, string option, string expected)
    {
        ScriptedFinderSystem machine = Printing("x1\n");

        (int exitCode, string output, string error) = machine.Run(Input, "-f", "x", binding, option);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expected, error);
        Assert.IsEmpty(machine.Commands.Requests);
    }

    [TestMethod]
    [DataRow(false, "/bin/zsh", null, "/bin/zsh -c list")]
    [DataRow(false, "/bin/zsh", "--with-shell=ruby -e", "ruby -e list")]
    [DataRow(true, null, null, "cmd /s/c \"list\"")]
    [DataRow(true, null, "--with-shell=powershell -NoProfile -Command", "powershell -NoProfile -Command list")]
    public void Run_TheReload_RunsThroughFzfsShell(bool isWindows, string? shell, string? option, string expected)
    {
        ScriptedFinderSystem machine = new() { IsWindows = isWindows };
        if (shell is not null)
        {
            machine.Variables["SHELL"] = shell;
        }

        machine.Run(Input, ["-f", "x", "--bind=start:reload:list", .. option is null ? Array.Empty<string>() : [option]]);

        Assert.AreEqual(expected, CommandLineOf(machine));
    }

    [TestMethod]
    public void Run_CancelledWhileTheReloadRuns_CancelsItAndPrintsNothing()
    {
        ScriptedFinderSystem machine = new();
        using CancellationTokenSource cancellation = new();
        machine.Commands.RespondUntilCancelled();
        using StringWriter output = new();
        SnipInvocation invocation = new(["-f", "x", "--bind=start:reload:list"], new UnreadableInput(), output, TextWriter.Null, cancellation.Token);
        cancellation.CancelAfter(TimeSpan.FromMilliseconds(20));

        Assert.Throws<OperationCanceledException>(() => CommandOn(machine).Run(invocation));

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    [DataRow(false, null, "list", "x-stdin\n", 0)]
    [DataRow(true, null, "list", "x1\n", 1)]
    [DataRow(true, "start:reload:other", "list", "x1\n", 1)]
    [DataRow(true, null, null, "x-sub/x\nx-walked\n", 0)]
    [DataRow(true, null, "", "x-sub/x\nx-walked\n", 0)]
    public void Run_WithoutAReload_ReadsStandardInputUnlessItIsATerminalThenTheDefaultCommandThenTheDirectory(
        bool inputIsTerminal, string? binding, string? defaultCommand, string expected, int commandsRun)
    {
        using WalkedDirectory directory = new("x-walked", "x-sub/x", "y");
        ScriptedFinderSystem machine = new() { InputIsTerminal = inputIsTerminal, Directory = directory.Path };
        machine.Commands.Respond(FzfProcessResult.Exited(4, "x1\n"));
        if (defaultCommand is not null)
        {
            machine.Variables["FZF_DEFAULT_COMMAND"] = defaultCommand;
        }

        (int exitCode, string output, _) = Run(
            machine,
            inputIsTerminal ? new UnreadableInput() : new StringReader(Input),
            ["-f", "x", "--walker=file", .. binding is null ? Array.Empty<string>() : ["--bind", binding]]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output.Replace('\\', '/'));
        Assert.HasCount(commandsRun, machine.Commands.Requests);
        if (commandsRun > 0)
        {
            Assert.AreEqual(binding is null ? "sh -c list" : "sh -c other", CommandLineOf(machine));
        }
    }

    [TestMethod]
    public void Run_NothingWalkedMatches_ExitsOne()
    {
        using WalkedDirectory directory = new("y");
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, Directory = directory.Path };

        (int exitCode, string output, _) = Run(machine, new UnreadableInput(), "-f", "x");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_AWalkedNameWithANewline_IsOneCandidate()
    {
        using WalkedDirectory directory = new("x\nnl");
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, Directory = directory.Path };

        (int exitCode, string output, _) = Run(machine, new UnreadableInput(), "-f", "nl");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x\nnl\n", output);
    }

    [TestMethod]
    public void Run_CancelledBeforeTheWalk_PrintsNothing()
    {
        using WalkedDirectory directory = new("x");
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, Directory = directory.Path };
        using StringWriter output = new();
        SnipInvocation invocation = new(["-f", "x"], new UnreadableInput(), output, TextWriter.Null, new CancellationToken(canceled: true));

        Assert.Throws<OperationCanceledException>(() => CommandOn(machine).Run(invocation));

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Run_WithoutSorting_PrintsEachMatchWhileStandardInputIsStillOpen()
    {
        Pipe typed = new();
        using LiveOutput output = new();
        Task<int> run = Start(new ScriptedFinderSystem(), new StreamReader(typed.Reader.AsStream()), output, "-f", "x", "--no-sort", "--print-query");
        Assert.AreEqual("x\n", await output.NextAsync(TestContext.CancellationToken));

        await typed.Writer.WriteAsync("x1\ny\nx2"u8.ToArray(), TestContext.CancellationToken);
        Assert.AreEqual("x1\n", await output.NextAsync(TestContext.CancellationToken));
        await typed.Writer.WriteAsync("b\nx3"u8.ToArray(), TestContext.CancellationToken);
        Assert.AreEqual("x2b\n", await output.NextAsync(TestContext.CancellationToken));
        Assert.IsFalse(run.IsCompleted);

        await typed.Writer.CompleteAsync();
        Assert.AreEqual(0, await run);
        Assert.AreEqual("x\nx1\nx2b\nx3\n", output.ToString());
    }

    [TestMethod]
    [DataRow("--bind=start:reload:list")]
    [DataRow("--bind=start:reload-sync:list")]
    [DataRow(null)]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Run_WithoutSorting_PrintsEachMatchWhileTheCommandStillRuns(string? reload)
    {
        LiveCommand command = new();
        using LiveOutput output = new();
        Task<int> run = Start(MachineAtTerminal(command), new UnreadableInput(), output, ["-f", "x", "--no-sort", .. reload is null ? Array.Empty<string>() : [reload]]);

        await command.PrintAsync("x1\ny\n");
        Assert.AreEqual("x1\n", await output.NextAsync(TestContext.CancellationToken));
        Assert.IsFalse(run.IsCompleted);

        await command.PrintAsync("x2\n");
        Assert.AreEqual("x2\n", await output.NextAsync(TestContext.CancellationToken));
        await command.EndAsync();
        Assert.AreEqual(0, await run);
    }

    [TestMethod]
    [DataRow]
    [DataRow("--no-sort", "--tac")]
    [DataRow("--no-sort", "--sync")]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Run_SortedOrReversedOrSynchronous_PrintsNothingBeforeTheInputEnds(params string[] options)
    {
        // A write to this pipe returns only once all of it has been read, so the second returns after the first was dealt with.
        Pipe typed = new(new PipeOptions(pauseWriterThreshold: 1, resumeWriterThreshold: 1));
        using LiveOutput output = new();
        Task<int> run = Start(new ScriptedFinderSystem(), new StreamReader(typed.Reader.AsStream()), output, ["-f", "x", .. options]);
        await typed.Writer.WriteAsync("x1\n"u8.ToArray(), TestContext.CancellationToken);
        await typed.Writer.WriteAsync("y\n"u8.ToArray(), TestContext.CancellationToken);
        Assert.AreEqual(string.Empty, output.ToString());

        await typed.Writer.CompleteAsync();

        Assert.AreEqual(0, await run);
        Assert.AreEqual("x1\n", output.ToString());
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Run_TheReaderOfTheOutputHasGone_StopsTheCommandAndSaysSo()
    {
        LiveCommand command = new();
        using GoneOutput output = new();
        Task<int> run = Start(MachineAtTerminal(command), new UnreadableInput(), output, "-f", "x", "--no-sort");

        await command.PrintAsync("x1\n");

        await Assert.ThrowsExactlyAsync<IOException>(() => run);
        Assert.IsTrue(command.WasStopped);
    }

    [TestMethod]
    public async Task Run_TheReaderOfTheOutputHasGoneDuringTheWalk_EndsTheWalkAndSaysSo()
    {
        using WalkedDirectory directory = new("x-walked", "x-sub/x");
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, Directory = directory.Path };
        using GoneOutput output = new();

        await Assert.ThrowsExactlyAsync<IOException>(() => Start(machine.ToSystem(), new UnreadableInput(), output, "-f", "x", "--no-sort"));
    }

    [TestMethod]
    public void Run_WithoutSortingInADirectory_PrintsWhatTheWalkFinds()
    {
        using WalkedDirectory directory = new("x-walked", "x-sub/x", "y");
        ScriptedFinderSystem machine = new() { InputIsTerminal = true, Directory = directory.Path };

        (int exitCode, string output, _) = Run(machine, new UnreadableInput(), "-f", "x", "--no-sort", "--walker=file");

        Assert.AreEqual(0, exitCode);
        Assert.AreSequenceEqual(["x-sub/x", "x-walked"], output.Replace('\\', '/').TrimEnd('\n').Split('\n').Order(StringComparer.Ordinal));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task Run_CancelledWithoutSorting_KeepsWhatItPrintedAndStopsTheCommand()
    {
        LiveCommand command = new();
        using LiveOutput output = new();
        using CancellationTokenSource cancellation = new();
        SnipInvocation invocation = new(["-f", "x", "--no-sort"], new UnreadableInput(), output, TextWriter.Null, cancellation.Token);
        Task<int> run = Task.Run(() => CommandOn(MachineAtTerminal(command)).Run(invocation), CancellationToken.None);
        await command.PrintAsync("x1\n");
        Assert.AreEqual("x1\n", await output.NextAsync(TestContext.CancellationToken));

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => run);
        Assert.IsTrue(command.WasStopped);
        Assert.AreEqual("x1\n", output.ToString());
    }

    [TestMethod]
    [DataRow]
    [DataRow("--no-sort")]
    public async Task Run_ACommandThatNeverStartsAndHasNoOutputToRead_MatchesNothing(params string[] options)
    {
        using LiveOutput output = new();

        int exitCode = await Start(MachineAtTerminal(new CommandThatCannotStart()), new UnreadableInput(), output, ["-f", "", "--print-query", .. options]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("\n", output.ToString());
    }

    private static ScriptedFinderSystem Printing(string printed)
    {
        ScriptedFinderSystem machine = new();
        machine.Commands.Respond(FzfProcessResult.Exited(0, printed));
        return machine;
    }

    private static string CommandLineOf(ScriptedFinderSystem machine)
    {
        FzfCommandLine commandLine = machine.Commands.Requests.Single().CommandLine;
        return string.Join(' ', [commandLine.Program, .. commandLine.RawArguments is string raw ? [raw] : commandLine.Arguments]);
    }

    private static FzfCommand CommandOn(ScriptedFinderSystem machine) => CommandOn(machine.ToSystem());

    private static FzfCommand CommandOn(FzfFinderSystem system) =>
        new(_ => null, path => throw new AssertFailedException(path), system);

    // Standard input is a terminal, and FZF_DEFAULT_COMMAND is set.
    private static FzfFinderSystem MachineAtTerminal(IFzfProcessRunner commands)
    {
        ScriptedFinderSystem machine = new() { InputIsTerminal = true };
        machine.Variables["FZF_DEFAULT_COMMAND"] = "list";
        return machine.ToSystem() with { ProcessRunner = commands };
    }

    private static Task<int> Start(ScriptedFinderSystem machine, TextReader input, TextWriter output, params string[] arguments) =>
        Start(machine.ToSystem(), input, output, arguments);

    private static Task<int> Start(FzfFinderSystem system, TextReader input, TextWriter output, params string[] arguments) =>
        Task.Run(() => CommandOn(system).Run(new SnipInvocation(arguments, input, output, TextWriter.Null, CancellationToken.None)));

    private static (int ExitCode, string Output, string Error) Run(ScriptedFinderSystem machine, TextReader input, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = CommandOn(machine).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>A standard input that fails the test when it is read.</summary>
    private sealed class UnreadableInput : TextReader
    {
        public override int Read() => throw new AssertFailedException("Standard input was read.");

        public override int Read(char[] buffer, int index, int count) => throw new AssertFailedException("Standard input was read.");
    }

    /// <summary>A command whose output a test gives while it runs.</summary>
    private sealed class LiveCommand : IFzfProcessRunner
    {
        private readonly Pipe printed = new();
        private readonly TaskCompletionSource ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Gets a value indicating whether the run was cancelled, which kills a real command.</summary>
        public bool WasStopped { get; private set; }

        public async Task PrintAsync(string text) => await printed.Writer.WriteAsync(Encoding.UTF8.GetBytes(text));

        public async Task EndAsync()
        {
            await printed.Writer.CompleteAsync();
            ended.SetResult();
        }

        public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
        {
            // As with a real command, a reader that fails does not end it; only its own end or cancelling does.
            _ = request.StandardOutputReader!(printed.Reader.AsStream(), cancellationToken);
            try
            {
                await ended.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                WasStopped = true;
                throw;
            }

            return FzfProcessResult.Exited(0);
        }
    }

    /// <summary>A real runner's answer to a command that cannot start: its output is never handed on.</summary>
    private sealed class CommandThatCannotStart : IFzfProcessRunner
    {
        public Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(FzfProcessResult.NotStarted("no shell"));
    }

    /// <summary>A standard output that hands each write to a test as it comes.</summary>
    private sealed class LiveOutput : StringWriter
    {
        private readonly Channel<string> writes = Channel.CreateUnbounded<string>();

        public ValueTask<string> NextAsync(CancellationToken cancellationToken) => writes.Reader.ReadAsync(cancellationToken);

        public override async Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
        {
            await base.WriteAsync(buffer, cancellationToken);
            writes.Writer.TryWrite(buffer.ToString());
        }
    }

    /// <summary>A standard output whose reader has gone.</summary>
    private sealed class GoneOutput : StringWriter
    {
        public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) => throw new IOException("Nobody reads this.");
    }

    /// <summary>A temporary directory holding empty files.</summary>
    private sealed class WalkedDirectory : IDisposable
    {
        public WalkedDirectory(params string[] files)
        {
            foreach (string file in files)
            {
                string path = System.IO.Path.Combine(Path, file);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                File.WriteAllText(path, string.Empty);
            }
        }

        public string Path { get; } = Directory.CreateTempSubdirectory("snip-fzf-").FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
