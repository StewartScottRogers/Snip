using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>--no-shell</c> and <c>MLR_NO_SHELL</c> with the pinned mlr 6.24.0. Every command appends a line to a file
/// beside the fixture, so a command that ran is seen whatever the two programs printed.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerNoShellDifferentialTests
{
    private const string Command = "echo x>> ../started.txt";
    private const string SystemCall = "end{print system(\"" + Command + "\")}";
    private const string Exec = "end{print exec(\"cmd\", [\"/c\", \"" + Command + "\"]) . exec(\"sh\", [\"-c\", \"" + Command + "\"])}";

    private static readonly Dictionary<string, string> NoVariables = [];
    private static readonly Dictionary<string, string> NoShell = new() { ["MLR_NO_SHELL"] = "1" };

    public TestContext TestContext { get; set; } = null!;

    /// <summary>The commands of the refused cases do run when nothing disables them: once for mlr and once for snip. None is sent records it does not read, which fails or not by chance.</summary>
    [TestMethod]
    [DataRow("-n", "put", SystemCall)]
    [DataRow("-n", "put", "-f", "command.mlr")]
    [DataRow("-n", "put", "end{print | \"sort >> ../started.txt\", 1}")]
    [DataRow("-n", "tee", "-p", Command)]
    public async Task Run_CommandsAllowed_BothProgramsStartTheCommand(params string[] arguments) =>
        Assert.AreEqual(2, (await MillerComparer.AssertMatchesCountingStartedCommandsAsync(this.TestContext, NoVariables, arguments)).StartedCommands);

    [TestMethod]
    [DataRow("-n", "put", SystemCall)]
    [DataRow("-n", "put", Exec)]
    [DataRow("-n", "put", "-f", "command.mlr")]
    [DataRow("-n", "put", "-s", "c=" + Command, "end{print system(@c)}")]
    [DataRow("-n", "put", "end{print system(3); print typeof(exec(\"nosuchprogram\")); print typeof(hostname())}")]
    [DataRow("--icsv", "--ojson", "put", "$c = system(\"" + Command + "\")", "in.csv")]
    [DataRow("--icsv", "--ojson", "join", "--prepipe", Command, "-j", "a", "-f", "in.csv", "in.csv")]
    public async Task Run_NoShell_FunctionsGiveErrorAsMlr(params string[] arguments) =>
        await this.AssertStartsNothingHoweverDisabledAsync(0, arguments);

    [TestMethod]
    [DataRow("print | \"" + Command + "\", $a")]
    [DataRow("printn | \"" + Command + "\", $a")]
    [DataRow("dump | \"" + Command + "\", $*")]
    [DataRow("tee | \"" + Command + "\", $*")]
    [DataRow("emit | \"" + Command + "\", $*")]
    [DataRow("emitp | \"" + Command + "\", mapsum($*, {})")]
    [DataRow("@c = 1; emitf | \"" + Command + "\", @c")]
    [DataRow("print \"before\"; NR == 2 {print | \"" + Command + "\", $a}")]
    public async Task Run_NoShell_RedirectsToACommandFailAsMlr(string program) =>
        await this.AssertStartsNothingHoweverDisabledAsync(1, "--icsv", "--ojson", "put", program, "in.csv");

    [TestMethod]
    [DataRow("--icsv", "--ojson", "tee", "-p", Command, "in.csv")]
    [DataRow("--icsv", "--ojson", "filter", "system(\"" + Command + "\") == \"\"", "in.csv")]
    public async Task Run_NoShell_VerbsFailAsMlr(params string[] arguments) =>
        await this.AssertStartsNothingHoweverDisabledAsync(1, arguments);

    [TestMethod]
    [DataRow("-n", "put", "--no-shell", SystemCall)]
    [DataRow("-n", "filter", "--no-shell", SystemCall)]
    [DataRow("-n", "put", SystemCall, "then", "put", "--no-shell", "true")]
    [DataRow("-n", "put", SystemCall, "then", "tee", "--no-shell", "x")]
    [DataRow("-n", "put", SystemCall, "then", "split", "--no-shell", "-n", "1")]
    [DataRow("-n", "put", SystemCall, "then", "join", "--no-shell", "-j", "a", "-f", "in.csv")]
    [DataRow("-n", "put", SystemCall, "--", "--no-shell")]
    [DataRow("-n", "put", SystemCall, "--", "--no-shell", "then", "cat")]
    [DataRow("-s", "noshell.args", "put", SystemCall)]
    public async Task Run_NoShellFlagElsewhere_StartsNothingAsMlr(params string[] arguments) =>
        await this.AssertStartsNothingAsync(0, NoVariables, arguments);

    [TestMethod]
    public async Task Run_NoShellFlagAfterTeeToACommand_StartsNothingAsMlr() =>
        await this.AssertStartsNothingAsync(1, NoVariables, "--icsv", "--ojson", "tee", "-p", Command, "then", "put", "--no-shell", "true", "in.csv");

    [TestMethod]
    [DataRow("true", 0)]
    [DataRow("True", 0)]
    [DataRow("TRUE", 0)]
    [DataRow("yes", 0)]
    [DataRow("Yes", 0)]
    [DataRow("YES", 0)]
    [DataRow("0", 2)]
    [DataRow("no", 2)]
    [DataRow("on", 2)]
    [DataRow("tRUE", 2)]
    [DataRow("2", 2)]
    public async Task Run_NoShellVariable_CountsTheValuesMlrCounts(string value, int startedCommands) =>
        Assert.AreEqual(startedCommands, (await MillerComparer.AssertMatchesCountingStartedCommandsAsync(
            this.TestContext, new Dictionary<string, string> { ["MLR_NO_SHELL"] = value }, "-n", "put", SystemCall)).StartedCommands);

    [TestMethod]
    public async Task Run_Mlrrc_CanDisableCommandsButNotNameOne()
    {
        await this.AssertStartsNothingAsync(0, new Dictionary<string, string> { ["MLRRC"] = "noshell.mlrrc" }, "-n", "put", SystemCall);
        await this.AssertStartsNothingAsync(1, new Dictionary<string, string> { ["MLRRC"] = "prepipe.mlrrc" }, "--icsv", "--ojson", "cat", "in.csv");
    }

    [TestMethod]
    [DataRow("ENV[\"MLR_NO_SHELL\"]=\"0\"")]
    [DataRow("ENV[\"MLR_NO_SHELL\"]=\"\"")]
    [DataRow("unset ENV[\"MLR_NO_SHELL\"]")]
    public async Task Run_ProgramChangesTheVariable_StillStartsNothingAsMlr(string statement)
    {
        await this.AssertStartsNothingHoweverDisabledAsync(0, "-n", "put", $"begin{{{statement}}}", "then", "put", SystemCall);
        await this.AssertStartsNothingHoweverDisabledAsync(1, "-n", "put", $"end{{{statement}; print | \"{Command}\", 1}}");
    }

    /// <summary>By the flag, by the variable, and by both.</summary>
    private async Task AssertStartsNothingHoweverDisabledAsync(int exitCode, params string[] arguments)
    {
        await this.AssertStartsNothingAsync(exitCode, NoVariables, ["--no-shell", .. arguments]);
        await this.AssertStartsNothingAsync(exitCode, NoShell, arguments);
        await this.AssertStartsNothingAsync(exitCode, NoShell, ["--no-shell", .. arguments]);
    }

    private async Task AssertStartsNothingAsync(int exitCode, IReadOnlyDictionary<string, string> environment, params string[] arguments)
    {
        (ProcessResult result, int startedCommands) = await MillerComparer.AssertMatchesCountingStartedCommandsAsync(this.TestContext, environment, arguments);

        Assert.AreEqual((exitCode, 0), (result.ExitCode, startedCommands), Encoding.UTF8.GetString(result.StandardError.Span));
    }
}
