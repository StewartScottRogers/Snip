using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 at a Linux pseudo-terminal on names with control characters. Standard output is the
/// same byte for byte; in messages snip also replaces the paths that rg sends raw (ADR-0452).
/// </summary>
/// <remarks>Linux only, as <see cref="PtyDriver"/> is. <see cref="RipgrepWindowsConsoleNamesTests"/> does it on Windows.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class RipgrepTerminalDifferentialTests
{
    private const string Missing = "gone\u001b[2J\n\t";
    private const string ShownMissing = "gone\uFFFD[2J\uFFFD\uFFFD";

    private static readonly FixtureTreeBuilder Fixture = CreateFixture();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("hit", "d")]
    [DataRow("--color=never", "hit", "d")]
    [DataRow("--no-heading", "-A1", "hit", "d")]
    [DataRow("--vimgrep", "hit", "d")]
    [DataRow("--column", "hit", "d")]
    [DataRow("-0", "hit", "d")]
    [DataRow("-l", "hit", "d")]
    [DataRow("-l", "-0", "hit", "d")]
    [DataRow("--files-without-match", "none", "d")]
    [DataRow("-c", "hit", "d")]
    [DataRow("--count-matches", "hit", "d")]
    [DataRow("--files", "d")]
    [DataRow("--files", "-0", "d")]
    [DataRow("--files", "--path-separator", "+", "d")]
    [DataRow("--files", "--path-separator", "\u001b", "d")]
    [DataRow("--field-match-separator", "\\x1b", "--no-heading", "hit", "d")]
    [DataRow("-r", "\u001b[1m", "hit", "d")]
    [DataRow("--hyperlink-format", "file://{path}#{line}", "hit", "d")]
    [DataRow("--hyperlink-format", "file://{path}", "--files", "d")]
    public async Task StandardOutput_IsTheTerminal_MatchesRg(params string[] arguments)
    {
        string[] sorted = ["--sort", "path", .. arguments];
        (PtyResult rgs, PtyResult snips) = await RunBothAsync(sorted, outputIsTerminal: true);

        Assert.Contains("\uFFFD", TextOf(rgs.TerminalOutput));
        Assert.AreEqual(TextOf(rgs.TerminalOutput), TextOf(snips.TerminalOutput));
        Assert.AreEqual(rgs.ExitCode, snips.ExitCode);
    }

    [TestMethod]
    public async Task StandardOutput_IsAFileWhileErrorIsTheTerminal_KeepsTheNamesAsRgDoes()
    {
        string[] arguments = ["--sort", "path", "--color=always", "-l", "hit", "d"];
        (PtyResult rgs, PtyResult snips) = await RunBothAsync(arguments, outputIsTerminal: false);

        Assert.Contains("\n\u001b", TextOf(rgs.StandardOutput));
        Assert.AreEqual(TextOf(rgs.StandardOutput), TextOf(snips.StandardOutput));
    }

    [TestMethod]
    [DataRow("-j1")]
    [DataRow("-j2")]
    public async Task Message_ErrorIsTheTerminal_ReplacesTheSecondPathTooWhereRgSendsItRaw(string threads)
    {
        string[] arguments = [threads, "hit", Missing, "d/plain"];
        (PtyResult rgs, PtyResult snips) = await RunBothAsync(arguments, outputIsTerminal: false);

        string expected = TextOf(rgs.TerminalOutput).Replace(Missing, ShownMissing, StringComparison.Ordinal);
        Assert.StartsWith($"rg: {ShownMissing}: ", expected);
        Assert.AreEqual(expected, TextOf(snips.TerminalOutput));
        Assert.AreEqual(rgs.ExitCode, snips.ExitCode);
    }

    private static string SnipProgram => Path.Combine(AppContext.BaseDirectory, "snip");

    // One file for each control character, and some whose characters must stay.
    private static FixtureTreeBuilder CreateFixture()
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile("d/plain", "hit \u001b[31mred\u009b\nafter\n")
            .AddFile("d/bin\u001b", "hit\0\n")
            .AddFile("d/kept \u00a0\u00e9\u200e\u202e\u2066\ufeff", "hit\n")
            .AddFile("d/sub\u001b\n/x", "hit\n");
        foreach (int control in Enumerable.Range(0x01, 0x1F).Concat(Enumerable.Range(0x7F, 0x21)))
        {
            fixture = fixture.AddFile($"d/{control:x2}-{(char)control}", "hit\nafter\n");
        }

        return fixture;
    }

    private static string FindRg()
    {
        string? rg = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        string? reason = rg is null ? $"rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")}." : PtyDriver.FindUnavailableReason();
        if (reason is not null)
        {
            Assert.Inconclusive(reason);
        }

        return rg!;
    }

    private static string TextOf(ReadOnlyMemory<byte> bytes) => Encoding.UTF8.GetString(bytes.Span);

    // Both run in one directory, whose path hyperlinks hold.
    private async Task<(PtyResult Rgs, PtyResult Snips)> RunBothAsync(string[] arguments, bool outputIsTerminal)
    {
        string rg = FindRg();
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-rg-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            PtyDriver driver = new(new TerminalSize(Columns: 200, Rows: 30)) { StandardOutputIsTerminal = outputIsTerminal };
            PtyResult rgs = await driver.RunAsync(new ProcessCommand(rg, arguments, directory), new PtyScript(), TestContext.CancellationToken);
            PtyResult snips = await driver.RunAsync(new ProcessCommand(SnipProgram, ["search", .. arguments], directory), new PtyScript(), TestContext.CancellationToken);
            return (rgs, snips);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
