namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> with <c>--show-annexed-size</c> and <c>--exclusive-size</c> and the pinned gdu 6.0.0 on the same tree of
/// git-annex links and of files that share no extents, and compares exit code, standard output and standard error byte for byte.
/// No case runs on macOS, which is not measured (ADR-0264); <see cref="GduSharedExtentsDifferentialTests"/> has files that share extents.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduSizeMeasureDifferentialTests
{
    private const string EmptyConfigFile = "empty.yaml";
    private const string Store = "../.git/annex/objects/qx/qX/";

    // More extents than one answer of the kernel's extent map holds.
    private const int WrittenBlocks = 700;
    private const int BlockLength = 4096;

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile(EmptyConfigFile, string.Empty)
        .AddFileOfSize("t/f1", 5000)
        .AddFileOfSize("t/f2", 3_000_000)
        .AddFileOfSize("t/sub/tiny", 3)
        .AddFile("t/empty", string.Empty)
        .AddFile("t/bad.zip", "no archive");

    // Links into an object store whose files are not there, one broken link that leads elsewhere, and one to a file.
    private static readonly (string Path, string Target)[] Links =
    [
        ("t/annexed", Store + "SHA256E-s967858083--3e54.mp4/SHA256E-s967858083--3e54.mp4"),
        ("t/slash", Store + "E-s88--x///"),
        ("t/second", Store + "E-m1-s66-s7--x"),
        ("t/plus", Store + "E-s+55--x"),
        ("t/toobig", Store + "E-s99999999999999999999--x"),
        ("t/nonumber", Store + "E-sX-s7--x"),
        ("t/nokey", Store + "xxx"),
        ("t/sub/elsewhere", "annex/E-s5--x"),
        ("t/there", "f1"),
    ];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("-npA t")]
    [DataRow("-npaA t")]
    [DataRow("-npLA t")]
    [DataRow("-npLaA t")]
    [DataRow("-npLaA --no-prefix --depth 3 t")]
    [DataRow("-npLaA --min-size 60 --show-symlink-target t")]
    public async Task ShowAnnexedSize_MatchesGdu(string commandLine) => await AssertMatchesGduAsync(commandLine);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("-np --no-prefix --exclusive-size t")]
    [DataRow("-npL --no-prefix --exclusive-size t")]
    [DataRow("-npa --no-prefix --exclusive-size t")]
    [DataRow("-np --no-prefix --exclusive-size --sequential --archive-browsing t")]
    [DataRow("-np --no-prefix --exclusive-size -t 9 t")]
    [DataRow("-np --no-prefix --exclusive-size t/fragmented")]
    [DataRow("-np --no-prefix --exclusive-size t/there")]
    public async Task ExclusiveSize_NoSharedExtents_MatchesGdu(string commandLine) => await AssertMatchesGduAsync(commandLine);

    private async Task AssertMatchesGduAsync(string commandLine)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-gdu-");
        try
        {
            using FixtureTree tree = Fixture.WriteTo(Path.Combine(temporary.FullName, "fixture"));
            foreach ((string path, string target) in Links)
            {
                File.CreateSymbolicLink(Path.Combine(tree.RootPath, path), target);
            }

            WriteFragmented(Path.Combine(tree.RootPath, "t", "fragmented"));
            string[] arguments = ["--config-file", EmptyConfigFile, .. commandLine.Split(' ')];
            ProcessResult upstream = await RunAsync(gdu, arguments, tree.RootPath);
            ProcessResult snip = await RunAsync(SnipExecutablePath, ["disk", .. arguments], tree.RootPath);

            Assert.AreEqual(string.Empty, ProcessResultComparer.DescribeDifferences(upstream, snip), $"gdu {commandLine}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string directory) =>
        new ChildProcessRunner().RunAsync(new ProcessCommand(executablePath, arguments, directory), TestContext.CancellationToken);

    // Every second block is a hole. The extents are on the disk before either program looks.
    private static void WriteFragmented(string path)
    {
        using FileStream file = File.Create(path);
        byte[] block = new byte[BlockLength];
        Array.Fill(block, (byte)'x');
        for (int index = 0; index < WrittenBlocks; index++)
        {
            file.Position = 2L * index * BlockLength;
            file.Write(block);
        }

        file.Flush(flushToDisk: true);
    }
}
