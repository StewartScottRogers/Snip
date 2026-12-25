using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Duff;

/// <summary>
/// Runs <c>snip duplicates</c> and the pinned duff 0.5.2 at a pseudo-terminal on names with control characters: duff writes them as they are,
/// snip as text, on each stream that is a terminal and on no other (ADR-0415). Nothing else differs.
/// </summary>
/// <remarks>Linux only, as <see cref="PtyDriver"/> is.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class DuffTerminalDifferentialTests
{
    private const string First = "esc\u001b[31mred";
    private const string Second = "line\nbreak\u007f\u009b31m";
    private const string Missing = "gone\u001b[2J";

    private static readonly (string Raw, string Shown)[] Names =
        [(First, @"esc\x1B[31mred"), (Second, @"line\x0Abreak\x7F\x9B31m"), (Missing, @"gone\x1B[2J")];

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder().AddFile(First, "same").AddFile("d/" + Second, "same");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow]
    [DataRow("-e")]
    [DataRow("-0")]
    [DataRow("-f", "\u001b[1m%n")]
    [DataRow("-q")]
    [DataRow("-r")]
    public async Task Names_BothStreamsAreTheTerminal_AreTextWhereDuffWritesThemRaw(params string[] options)
    {
        string[] arguments = [.. options, First, Missing, options.Contains("-r") ? "d" : "d/" + Second];

        PtyResult duffs = await RunAsync(FindDuff(), arguments, outputIsTerminal: true);
        PtyResult snips = await RunAsync(SnipProgram, ["duplicates", .. arguments], outputIsTerminal: true);

        string raw = TextOf(duffs.TerminalOutput);
        Assert.Contains(options.Contains("-e") ? Second : First, raw);
        Assert.AreEqual(ShownIn(raw), TextOf(snips.TerminalOutput));
        Assert.AreEqual(duffs.ExitCode, snips.ExitCode);
    }

    [TestMethod]
    public async Task Names_OnlyStandardErrorIsTheTerminal_AreTextThereAndRawInTheFile()
    {
        string[] arguments = [First, Missing, "d/" + Second];

        PtyResult duffs = await RunAsync(FindDuff(), arguments, outputIsTerminal: false);
        PtyResult snips = await RunAsync(SnipProgram, ["duplicates", .. arguments], outputIsTerminal: false);

        Assert.AreEqual(ShownIn(TextOf(duffs.TerminalOutput)), TextOf(snips.TerminalOutput));
        Assert.AreEqual(TextOf(duffs.StandardOutput), TextOf(snips.StandardOutput));
        Assert.Contains(First, TextOf(snips.StandardOutput));
    }

    private static string SnipProgram => Path.Combine(AppContext.BaseDirectory, "snip");

    private static string FindDuff()
    {
        string? duff = UpstreamEnvironment.Find("duff", System.Environment.GetEnvironmentVariable);
        string? reason = duff is null ? $"duff is not installed: set {UpstreamEnvironment.VariableName("duff")}." : PtyDriver.FindUnavailableReason();
        if (reason is not null)
        {
            Assert.Inconclusive(reason);
        }

        return duff!;
    }

    private static string ShownIn(string raw) =>
        Names.Aggregate(raw, (text, name) => text.Replace(name.Raw, name.Shown, StringComparison.Ordinal));

    private static string TextOf(ReadOnlyMemory<byte> bytes) => Encoding.UTF8.GetString(bytes.Span);

    private async Task<PtyResult> RunAsync(string program, string[] arguments, bool outputIsTerminal)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            PtyDriver driver = new(new TerminalSize(Columns: 200, Rows: 30)) { StandardOutputIsTerminal = outputIsTerminal };
            return await driver.RunAsync(new ProcessCommand(program, arguments, directory), new PtyScript(), TestContext.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
