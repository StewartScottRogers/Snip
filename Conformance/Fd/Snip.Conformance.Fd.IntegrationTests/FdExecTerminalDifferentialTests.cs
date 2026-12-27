using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Compares which of its standard streams a program started by <c>snip find -x</c> or <c>-X</c> finds to be a terminal with what it finds
/// under the pinned fd 10.5.2, both under a pseudo-terminal (ADR-0506). The terminal is util-linux's <c>script</c>, so these run on Linux only.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class FdExecTerminalDifferentialTests
{
    private const string ScriptPath = "/usr/bin/script";

    // Says of each stream whether it is a terminal, and what an empty or redirected standard input gives.
    private const string Probe =
        "for n in 0 1 2; do if [ -t $n ]; then printf y; else printf n; fi; done; echo; [ -t 0 ] || cat\n";

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("only.txt", "x\n")
        .AddFile("probe.sh", Probe)
        .AddFile("input", "typed\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-X")]
    [DataRow("-j1 -X")]
    [DataRow("-j4 -X")]
    [DataRow("-j1 -x")]
    [DataRow("--threads=1 -x")]
    [DataRow("-j4 -x")]
    public Task TheCommandsStreams_AtATerminal_MatchFds(string options) => AssertMatchesFdAsync(options, string.Empty);

    [TestMethod]
    [DataRow("-X", "> out; cat out")]
    [DataRow("-j1 -x", "> out; cat out")]
    [DataRow("-j4 -x", "> out; cat out")]
    [DataRow("-X", "2> out; cat out")]
    [DataRow("-j1 -x", "2> out; cat out")]
    [DataRow("-X", "< input")]
    [DataRow("-j1 -x", "< input")]
    [DataRow("-j4 -x", "< input")]
    [DataRow("-X", "| cat")]
    public Task TheCommandsStreams_WithARedirection_MatchFds(string options, string redirection) => AssertMatchesFdAsync(options, redirection);

    // What an editor finds: the terminal's own modes, unchanged.
    [TestMethod]
    [DataRow("-X")]
    [DataRow("-j1 -x")]
    public Task TheTerminalsModes_UnderTheCommand_MatchFds(string options) =>
        AssertMatchesFdAsync(["^only", .. options.Split(' '), "sh", "-c", "stty -a"], string.Empty);

    [TestMethod]
    public Task ListDetails_AtATerminal_MatchesFds() => AssertMatchesFdAsync(["^only", "-l", "--color=never"], string.Empty);

    private Task AssertMatchesFdAsync(string options, string redirection) =>
        AssertMatchesFdAsync(["^only", .. options.Split(' '), "sh", "probe.sh"], redirection);

    private async Task AssertMatchesFdAsync(string[] arguments, string redirection)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null || !File.Exists(ScriptPath))
        {
            Assert.Inconclusive($"Needs {ScriptPath}, and fd: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.sh.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-terminal-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ScriptRunner(redirection), fd, Path.Combine(AppContext.BaseDirectory, "snip"))
                .RunAsync(new DifferentialCase(["find"], arguments), Fixture, Path.Combine(temporary.FullName, "tree"), TestContext.CancellationToken);

            Assert.AreNotEqual(0, outcome.Upstream.StandardOutput.Length);
            Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>Runs a program under a pseudo-terminal, redirected as given. The result's standard output holds what reached the terminal.</summary>
    /// <param name="redirection">What the shell is told after the command, such as <c>&gt; out; cat out</c>.</param>
    private sealed class ScriptRunner(string redirection) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            StringBuilder shellCommand = new("stty -onlcr cols 80 rows 24;");
            foreach (string word in command.Arguments.Prepend(command.ExecutablePath))
            {
                shellCommand.Append(" '").Append(word.Replace("'", @"'\''", StringComparison.Ordinal)).Append('\'');
            }

            shellCommand.Append(' ').Append(redirection);

            // -q: no start and end messages; -e: exit with the command's exit code; /dev/null: keep no typescript.
            return new ChildProcessRunner().RunAsync(
                command with { ExecutablePath = ScriptPath, Arguments = ["-q", "-e", "-c", shellCommand.ToString(), "/dev/null"] },
                cancellation);
        }
    }
}
