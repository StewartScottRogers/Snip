namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 over content that is not UTF-8, from files and from standard input, and
/// compares exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>git, which every machine that builds Snip has, stands in for the pager: <c>git stripspace</c> prints the text it is given.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class BatBytesDifferentialTests
{
    private const string EmptyConfigFile = "empty-config";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly byte[] Latin1 = [0x78, 0xFF, 0xFE, 0x0A, 0x79, 0xE9, 0x0A];

    private static readonly Dictionary<string, byte[]> Contents = new()
    {
        ["latin1"] = Latin1,
        ["no-line-feed"] = [0x78, 0xE9],
        ["utf8"] = "é€\n"u8.ToArray(),
        ["half"] = [0x63, 0xC3],
        ["rest"] = [0xA9, 0x0A],
        ["zeros"] = [0x61, 0x00, 0x62, 0xFF, 0x0D, 0x00, 0x0A, 0x80, 0x0A],
        ["carriage-returns"] = [0x61, 0x0D, 0x62, 0xE9, 0x0D, 0x63, 0x0D, 0x0A, 0x0D, 0x0A, 0xE9, 0x0D],
        ["utf8-mark"] = [0xEF, 0xBB, 0xBF, 0x62, 0xE9, 0x0A, 0x32, 0x0A],
        ["utf16le"] = [0xFF, 0xFE, 0x61, 0x00, 0x0A, 0x00, 0xE9, 0x00, 0x0A, 0x00, 0x0A, 0x0A, 0x0A, 0x00],
        ["utf16be"] = [0xFE, 0xFF, 0x00, 0x61, 0x00, 0x0A, 0x00, 0xE9, 0x0A, 0x00, 0x00, 0x0A],
        ["every-byte"] = [.. Enumerable.Range(0, 300_001).Select(index => (byte)(index * 7 % 256))],
    };

    private static readonly FixtureTreeBuilder Fixture = Contents.Aggregate(
        new FixtureTreeBuilder().AddFile(EmptyConfigFile, string.Empty),
        (tree, content) => tree.AddFile(content.Key, content.Value));

    private static readonly Dictionary<string, string?> Environment = new()
    {
        ["BAT_CONFIG_PATH"] = EmptyConfigFile,
        ["BAT_CONFIG_DIR"] = "no-config",
        ["BAT_CACHE_PATH"] = "no-cache",
        ["BAT_OPTS"] = null,
        ["BAT_PAGER"] = null,
        ["BAT_PAGING"] = null,
        ["BAT_STYLE"] = null,
        ["BAT_TABS"] = null,
        ["BAT_THEME"] = null,
        ["BAT_THEME_DARK"] = null,
        ["BAT_THEME_LIGHT"] = null,
        ["BAT_WIDTH"] = null,
        ["NO_COLOR"] = null,
        ["PAGER"] = null,
    };

    public static IEnumerable<string> ContentNames => Contents.Keys;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DynamicData(nameof(ContentNames))]
    public async Task File_MatchesBat(string name) => await AssertMatchesBatAsync([name], []);

    [TestMethod]
    [DynamicData(nameof(ContentNames))]
    public async Task StandardInput_MatchesBat(string name) => await AssertMatchesBatAsync([], Contents[name]);

    [TestMethod]
    [DataRow("-pp latin1")]
    [DataRow("utf8 - half rest latin1")]
    [DataRow("-r 1:1 -")]
    [DataRow("-r 1:1 - -")]
    [DataRow("-u -")]
    [DataRow("-n --terminal-width=40 -r 1:1 - utf16le -")]
    [DataRow("-s carriage-returns")]
    [DataRow("-r 2: utf16le")]
    [DataRow("-A latin1 -")]
    [DataRow("-n --terminal-width=40 latin1")]
    [DataRow("-n --terminal-width=40 -")]
    [DataRow("-n --terminal-width=40 utf16le")]
    public async Task Options_MatchesBat(string commandLine) => await AssertMatchesBatAsync(commandLine.Split(' '), Latin1);

    [TestMethod]
    public async Task Pager_MatchesBat() => await AssertMatchesBatAsync(["--paging=always", "--pager=git stripspace", "utf8", "latin1", "-"], Latin1);

    private async Task AssertMatchesBatAsync(string[] arguments, byte[] standardInput)
    {
        string? bat = UpstreamEnvironment.Find("bat", System.Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-bytes-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), bat, SnipExecutablePath).RunAsync(
                new DifferentialCase(["view"], arguments) { Environment = Environment, StandardInput = standardInput },
                Fixture,
                Path.Combine(temporary.FullName, "fixture"),
                TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"bat {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
