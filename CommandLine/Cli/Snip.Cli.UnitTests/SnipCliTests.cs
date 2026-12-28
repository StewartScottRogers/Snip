using Snip.Command.Abstractions;

namespace Snip.Cli;

[TestClass]
public sealed class SnipCliTests
{
    private sealed class RecordingCommand : ISnipCommand
    {
        public IReadOnlyList<string>? ReceivedArguments { get; private set; }

        public string Name => "find";

        public string Summary => "Find things";

        public UpstreamReference Upstream { get; } = new("fd", new Uri("https://github.com/sharkdp/fd"));

        public int Run(SnipInvocation invocation)
        {
            ReceivedArguments = invocation.Arguments;
            return 7;
        }
    }

    // Stands for a command whose library the computer will not load: everything but its name throws as the runtime would.
    private sealed class UnloadableCommand(Exception failure) : ISnipCommand
    {
        public string Name => "csv";

        public string Summary => throw failure;

        public UpstreamReference Upstream => throw failure;

        public int Run(SnipInvocation invocation) => throw failure;
    }

    private static readonly Exception[] LoadFailures = [new FileNotFoundException(), new FileLoadException(), new BadImageFormatException(), new TypeLoadException()];

    private static (int ExitCode, string Output, string Error) Run(IReadOnlyList<ISnipCommand> commands, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = SnipCli.Run(commands, new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    [DataRow(new string[0])]
    [DataRow(new[] { "--help" })]
    [DataRow(new[] { "-h" })]
    public void Run_WithNoArgumentsOrHelp_ListsEveryCommand(string[] arguments)
    {
        (int exitCode, string output, string error) = Run([new RecordingCommand()], arguments);

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.Contains(output, "Usage: snip <command> [options]");
        StringAssert.Contains(output, "  find  Find things (from fd)");
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_HelpWhenACommandCannotBeLoaded_StillListsEveryCommand()
    {
        foreach (Exception failure in LoadFailures)
        {
            (int exitCode, string output, string error) = Run([new UnloadableCommand(failure), new RecordingCommand()], "--help");

            Assert.AreEqual(SnipExitCodes.Success, exitCode);
            StringAssert.Contains(output, "  csv   cannot be loaded: a file it needs is missing, damaged or blocked");
            StringAssert.Contains(output, "  find  Find things (from fd)");
            Assert.AreEqual(string.Empty, error);
        }
    }

    [TestMethod]
    [DataRow(new[] { "--ai-help" }, "- `csv`: `snip csv`, cannot be loaded")]
    [DataRow(new[] { "--ai-help", "csv" }, "This command cannot be loaded")]
    [DataRow(new[] { "--ai-help", "all" }, "This command cannot be loaded")]
    public void Run_AiHelpWhenACommandCannotBeLoaded_SaysSoAndSucceeds(string[] arguments, string expected)
    {
        (int exitCode, string output, _) = Run([new UnloadableCommand(new FileLoadException()), new RecordingCommand()], arguments);

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.Contains(output, expected);
    }

    [TestMethod]
    public void Run_HelpWhenACommandFailsForAnotherReason_DoesNotHideTheFailure()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Run([new UnloadableCommand(new InvalidOperationException())], "--help"));
    }

    [TestMethod]
    public void Run_HelpWithNoCommands_ListsNoCommandAndTheOptions()
    {
        (int exitCode, string output, _) = Run([], "--help");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.Contains(output, "Commands:" + Environment.NewLine + Environment.NewLine + "Options:");
        StringAssert.Contains(output, "--ai-help [category]");
    }

    [TestMethod]
    public void Run_AiHelp_WritesTheAiHelpCategories()
    {
        (int exitCode, string output, string error) = Run([new RecordingCommand()], "--ai-help");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.StartsWith(output, "# snip --ai-help" + Environment.NewLine);
        StringAssert.Contains(output, "- `find`:");
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_AiHelpWithACategory_PassesTheCategoryOn()
    {
        (int exitCode, string output, _) = Run([new RecordingCommand()], "--ai-help", "find");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.StartsWith(output, "## snip find" + Environment.NewLine);
    }

    [TestMethod]
    public void Run_Version_PrintsTheVersion()
    {
        (int exitCode, string output, _) = Run([], "--version");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual($"snip {SnipCli.Version}{Environment.NewLine}", output);
    }

    [TestMethod]
    public void Run_UnknownCommand_ReportsItOnStandardError()
    {
        (int exitCode, string output, string error) = Run([new RecordingCommand()], "nope");

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.Contains(error, "snip: unknown command 'nope'");
    }

    [TestMethod]
    public void Run_KnownCommand_PassesTheRemainingArgumentsAndReturnsItsExitCode()
    {
        RecordingCommand command = new();

        (int exitCode, _, _) = Run([command], "find", "-e", "json");

        Assert.AreEqual(7, exitCode);
        CollectionAssert.AreEqual(new[] { "-e", "json" }, command.ReceivedArguments!.ToArray());
    }
}
