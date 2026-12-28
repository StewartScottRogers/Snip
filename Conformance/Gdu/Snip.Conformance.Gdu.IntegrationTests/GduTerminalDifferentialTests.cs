using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Compares what <c>snip disk</c> and the pinned gdu 6.0.0 write to a pseudo-terminal, byte for byte: the coloured listing and
/// what turns its colours off (ADR-0294), and the progress line without <c>-p</c> (ADR-0414). Only the control characters of a name differ (ADR-0415).
/// </summary>
/// <remarks>Linux and macOS: the pseudo-terminal is the system's <c>script</c>, util-linux's or the BSD one (ADR-0564).</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
public sealed class GduTerminalDifferentialTests
{
    private const string ScriptPath = "/usr/bin/script";

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("empty.yaml", string.Empty)
        .AddFile("export.json", "[1,2,{\"progname\":\"gdu\"},[{\"name\":\"/d\"},{\"name\":\"f\",\"asize\":2000}]]")
        .AddFile("no-color.yaml", "no-color: true\n")
        .AddFile("style.yaml", "style:\n  result-row:\n    number-color: \"#00ff00\"\n    directory-color: green\n")
        .AddFileOfSize("t/a/one.txt", 1000)
        .AddFileOfSize("t/a/b/two.json", 5000)
        .AddFileOfSize("t/c/x.yaml", 1)
        .AddFileOfSize("t/.h/h.txt", 300)
        .AddFileOfSize("names/esc\u001b[31mred", 4)
        .AddFileOfSize("names/line\nbreak", 3)
        .AddFileOfSize("names/bidi\u202Etxt.exe", 2)
        .AddFileOfSize("names/c1\u009B31m", 1);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-npa t")]
    [DataRow("-npaC t")]
    [DataRow("-npa --si t")]
    [DataRow("-npa --no-prefix t")]
    [DataRow("-spa t")]
    [DataRow("-pa -t 2 t")]
    [DataRow("-npa --depth 2 t")]
    [DataRow("-npa t/a t/c")]
    [DataRow("-npa t/a/one.txt")]
    [DataRow("-npac t")]
    [DataRow("-npa --config-file no-color.yaml t")]
    [DataRow("-npa --config-file no-color.yaml --no-color=false t")]
    [DataRow("-npa --config-file style.yaml t")]
    [DataRow("-np nosuch")]
    [DataRow("-na t")]
    [DataRow("-nac t")]
    [DataRow("-nau t")]
    [DataRow("-sa t")]
    [DataRow("-a -t 2 t")]
    [DataRow("-na --depth 1 t")]
    [DataRow("-na t/a t/c")]
    [DataRow("-na t/a t/c/x.yaml")]
    [DataRow("-na t/a/one.txt")]
    [DataRow("-n nosuch")]
    [DataRow("-na -f export.json")]
    [DataRow("-nacu -f export.json")]
    [DataRow("-n -f empty.yaml")]
    [DataRow("-n -f nosuch.json")]
    [DataRow("-n -f t")]
    [DataRow("-o written.json t")]
    [DataRow("-cu -o written.json t")]
    [DataRow("-o written.json nosuch")]
    [DataRow("-o written.json t/a/one.txt")]
    [DataRow("-n -D scan.sqlite t")]
    public Task Listing_AtATerminal_MatchesGdu(string commandLine) => AssertMatchesGduAsync(commandLine, "xterm-256color", null);

    [TestMethod]
    [DataRow("xterm-256color", "1")]
    [DataRow("xterm-256color", "")]
    [DataRow("dumb", null)]
    [DataRow("", null)]
    [DataRow(null, null)]
    public Task Listing_ColourVariables_MatchesGdu(string? term, string? noColor) => AssertMatchesGduAsync("-npaC t", term, noColor);

    /// <summary>Snip writes the control characters of a name as text where gdu writes them as they are (ADR-0415), and nothing else differs.</summary>
    [TestMethod]
    [DataRow("-npa names")]
    [DataRow("-npac names")]
    [DataRow("-npa --depth 1 names")]
    [DataRow("-pa -t 3 names")]
    [DataRow("-spa names/esc\u001b[31mred")]
    [DataRow("-np names/c1\u009B31mnosuch")]
    [DataRow("-n -f line\nbreak")]
    public async Task Names_ControlCharacters_AreTextWhereGduWritesThemRaw(string commandLine)
    {
        DifferentialOutcome outcome = await RunAsync(commandLine, "xterm-256color", null);

        string gdus = Encoding.UTF8.GetString(outcome.Upstream.StandardOutput.Span);
        string expected = gdus
            .Replace("esc\u001b[31mred", @"esc\x1b[31mred", StringComparison.Ordinal)
            .Replace("line\nbreak", @"line\nbreak", StringComparison.Ordinal)
            .Replace("c1\u009B31m", @"c1\u009b31m", StringComparison.Ordinal);
        Assert.IsFalse(outcome.IsMatch);
        Assert.AreEqual(expected, Encoding.UTF8.GetString(outcome.Snip.StandardOutput.Span));
        Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode);
    }

    private async Task AssertMatchesGduAsync(string commandLine, string? term, string? noColor)
    {
        DifferentialOutcome outcome = await RunAsync(commandLine, term, noColor);
        Assert.IsTrue(outcome.IsMatch, $"gdu {commandLine}{Environment.NewLine}{outcome.DifferenceReport}");
    }

    private async Task<DifferentialOutcome> RunAsync(string commandLine, string? term, string? noColor)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null || !File.Exists(ScriptPath))
        {
            Assert.Inconclusive($"Needs {ScriptPath}, and gdu: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.sh.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-gdu-terminal-");
        try
        {
            DifferentialCase differentialCase = new(["disk"], ["--config-file", "empty.yaml", .. commandLine.Split(' ')])
            {
                Environment = new Dictionary<string, string?> { ["TERM"] = term, ["NO_COLOR"] = noColor, ["BLOCK_SIZE"] = null, ["BLOCKSIZE"] = null },
            };
            UntimedProgressRunner runner = new(new PseudoTerminalRunner(new ChildProcessRunner(), ScriptPath, OperatingSystem.IsMacOS()));
            DifferentialOutcome outcome = await new DifferentialHarness(runner, gdu, Path.Combine(AppContext.BaseDirectory, "snip"))
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            // gdu's own errors reach the terminal. What is written here is script's: it ran neither program, and both would match.
            Assert.AreEqual(string.Empty, Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span), $"{ScriptPath} failed.");
            return outcome;
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
