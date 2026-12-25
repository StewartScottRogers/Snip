using System.Globalization;
using System.Text;

namespace Snip.Conformance.Bat;

/// <summary>
/// Compares what <c>snip view</c> and the pinned bat 0.27.0 write to a pseudo-terminal, byte for byte, when nothing says how to
/// page, colour or decorate (ADR-0319). The terminal is util-linux's <c>script</c>, so these run on Linux only.
/// </summary>
/// <remarks><c>cat -E</c> stands in for the pager: it waits for no key, and marks with <c>$</c> each line it was given. The theme
/// is named, because asking the terminal for its colours would wait for an answer <c>script</c> does not give.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class BatTerminalDifferentialTests
{
    private const string ScriptPath = "/usr/bin/script";

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("empty.conf", string.Empty)
        .AddFile("no-color.conf", "--color=never\n")
        .AddFile("no-paging.conf", "--paging=never\n")
        .AddFile("no-decorations.conf", "--decorations=never\n")
        .AddFile("numbers.conf", "--style=numbers\n")
        .AddFile("number-option.conf", "-n\n")
        .AddFile("a.txt", "a\nb\n")
        .AddFile("r.rs", "fn main() {\n\tlet x = 1; // hi\n}\n")
        .AddFile("long.txt", "one two three four five six seven eight nine ten eleven\n")
        .AddFile("b.bin", "x\0y")
        .AddFile("empty.txt", string.Empty)
        .AddFile("esc.txt", "p\u001b[31mred\u001b[0m \u001b]0;t\u0007 \b c\rd\u001b[2J\u009b31m\n")
        .AddFile("n\u001b[31mx\u0007.txt", "a\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("r.rs")]
    [DataRow("-p r.rs")]
    [DataRow("-pp r.rs")]
    [DataRow("-P r.rs")]
    [DataRow("--color=never r.rs")]
    [DataRow("--color=auto r.rs")]
    [DataRow("--decorations=never r.rs")]
    [DataRow("--decorations=auto r.rs")]
    [DataRow("--paging=never r.rs")]
    [DataRow("--paging=auto r.rs")]
    [DataRow("--paging=always r.rs")]
    [DataRow("--style=numbers r.rs")]
    [DataRow("--style=auto r.rs")]
    [DataRow("--style=-grid r.rs")]
    [DataRow("-n r.rs")]
    [DataRow("long.txt")]
    [DataRow("-p long.txt")]
    [DataRow("-S long.txt")]
    [DataRow("--terminal-width=-10 long.txt")]
    [DataRow("a.txt long.txt empty.txt")]
    [DataRow("missing.txt a.txt")]
    [DataRow("missing.txt")]
    [DataRow("b.bin")]
    [DataRow("-pp b.bin")]
    [DataRow("-A b.bin")]
    [DataRow("esc.txt")]
    [DataRow("-pp esc.txt")]
    [DataRow("-pp --sanitize=auto esc.txt")]
    [DataRow("-A esc.txt")]
    [DataRow("n\u001b[31mx\u0007.txt")]
    [DataRow("missing\u001b[31mx\u0007.txt")]
    [DataRow("--pager=nosuch a.txt")]
    [DataRow("--pager=false a.txt")]
    [DataRow("--pager=bat a.txt")]
    public Task File_AtATerminal_MatchesBat(string commandLine) => AssertMatchesBatAsync(commandLine, 40);

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(5)]
    [DataRow(8)]
    [DataRow(12)]
    [DataRow(200)]
    public Task Width_OfTheTerminal_MatchesBat(int columns) => AssertMatchesBatAsync("-P r.rs", columns);

    [TestMethod]
    [DataRow("NO_COLOR", "1")]
    [DataRow("NO_COLOR", "")]
    [DataRow("TERM", "dumb")]
    [DataRow("TERM", null)]
    [DataRow("COLORTERM", "truecolor")]
    [DataRow("BAT_PAGER", "")]
    [DataRow("BAT_PAGER", "head -c 0")]
    [DataRow("BAT_STYLE", "numbers")]
    [DataRow("BAT_CONFIG_PATH", "no-color.conf")]
    [DataRow("BAT_CONFIG_PATH", "no-paging.conf")]
    [DataRow("BAT_CONFIG_PATH", "no-decorations.conf")]
    [DataRow("BAT_CONFIG_PATH", "numbers.conf")]
    [DataRow("BAT_CONFIG_PATH", "number-option.conf")]
    public Task Variable_AtATerminal_MatchesBat(string name, string? value) => AssertMatchesBatAsync("r.rs", 40, (name, value));

    [TestMethod]
    [DataRow("")]
    [DataRow("-")]
    [DataRow("- r.rs")]
    [DataRow("r.rs")]
    public Task StandardInputFromAFile_AtATerminal_MatchesBat(string commandLine) => AssertMatchesBatAsync(commandLine, 40, input: "a.txt");

    private async Task AssertMatchesBatAsync(string commandLine, int columns, (string Name, string? Value)? variable = null, string? input = null)
    {
        string? bat = UpstreamEnvironment.Find("bat", Environment.GetEnvironmentVariable);
        if (bat is null || !File.Exists(ScriptPath))
        {
            Assert.Inconclusive($"Needs {ScriptPath}, and bat: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.sh.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-terminal-");
        try
        {
            DifferentialCase differentialCase = new(["view"], commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { Environment = EnvironmentWith(variable) };
            DifferentialOutcome outcome = await new DifferentialHarness(new ScriptRunner(columns, input), bat, Path.Combine(AppContext.BaseDirectory, "snip"))
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"bat {commandLine}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static Dictionary<string, string?> EnvironmentWith((string Name, string? Value)? variable)
    {
        Dictionary<string, string?> environment = new[]
        {
            "BAT_OPTS", "BAT_PAGING", "BAT_STYLE", "BAT_TABS", "BAT_THEME_DARK", "BAT_THEME_LIGHT", "BAT_WIDTH",
            "COLORTERM", "NO_COLOR", "PAGER",
        }.ToDictionary(name => name, _ => (string?)null);
        environment["BAT_CONFIG_PATH"] = "empty.conf";
        environment["BAT_CONFIG_DIR"] = "no-config"; // Not the developer's own syntaxes, themes and cache.
        environment["BAT_CACHE_PATH"] = "no-cache";
        environment["BAT_PAGER"] = "cat -E";
        environment["BAT_THEME"] = "Monokai Extended";
        environment["TERM"] = "xterm-256color";
        if (variable is not null)
        {
            environment[variable.Value.Name] = variable.Value.Value;
        }

        return environment;
    }

    /// <summary>Runs a program with a pseudo-terminal of a given width as its standard streams. The result's standard output holds
    /// what it wrote to both, and the terminal does not turn <c>\n</c> into <c>\r\n</c>.</summary>
    /// <param name="columns">The terminal's width.</param>
    /// <param name="input">The file standard input is read from, or <see langword="null"/> for the terminal.</param>
    private sealed class ScriptRunner(int columns, string? input) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            StringBuilder shellCommand = new(string.Create(CultureInfo.InvariantCulture, $"stty -onlcr cols {columns} rows 24; exec"));
            foreach (string word in command.Arguments.Prepend(command.ExecutablePath))
            {
                shellCommand.Append(" '").Append(word.Replace("'", @"'\''", StringComparison.Ordinal)).Append('\'');
            }

            if (input is not null)
            {
                shellCommand.Append(" < ").Append(input);
            }

            // -q: no start and end messages; -e: exit with the program's exit code; /dev/null: keep no typescript.
            return new ChildProcessRunner().RunAsync(
                command with { ExecutablePath = ScriptPath, Arguments = ["-q", "-e", "-c", shellCommand.ToString(), "/dev/null"] },
                cancellation);
        }
    }
}
