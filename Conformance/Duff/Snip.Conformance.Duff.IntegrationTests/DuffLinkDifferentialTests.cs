namespace Snip.Conformance.Duff;

/// <summary>
/// Compares <c>snip duplicates</c> with duff 0.5.2 on a tree that holds links: <c>-H</c>, <c>-L</c>, <c>-P</c> over
/// symbolic links and <c>-p</c> over a hard link. Every link points inside the temporary tree.
/// </summary>
/// <remarks>
/// As <see cref="DuffDifferentialTests" />, every case ends Inconclusive until <c>SNIP_UPSTREAM_DUFF</c> names a duff, and
/// each directory a case walks holds a single entry, so the order of the walk is the same on every file system. duff 0.5.2
/// passes over a link to a directory without a word under every option, so only the link to a file tells them apart.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class DuffLinkDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    // target/inner.txt and same.txt hold the same bytes. The links are made after the files are written:
    // linkdir -> target, tree/nested-link -> ../target, link.txt -> same.txt, and hard.txt is a hard link of same.txt.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("same.txt", "duplicate content\n")
        .AddFile("copy.txt", "duplicate content\n")
        .AddFile("target/inner.txt", "duplicate content\n")
        .AddDirectory("tree");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(new string[] { })]
    [DataRow(new[] { "-H" })]
    [DataRow(new[] { "-L" })]
    [DataRow(new[] { "-P" })]
    [DataRow(new[] { "-L", "-P" })]
    [DataRow(new[] { "-P", "-L" })]
    [DataRow(new[] { "-L", "-H" })]
    [DataRow(new[] { "-H", "-L" })]
    public async Task LinkToADirectoryNamedAsOperand_MatchesDuff(string[] options) =>
        await AssertMatchesDuffAsync([.. options, "-r", "same.txt", "linkdir"]);

    [TestMethod]
    [DataRow(new string[] { })]
    [DataRow(new[] { "-H" })]
    [DataRow(new[] { "-L" })]
    [DataRow(new[] { "-P" })]
    public async Task LinkToADirectoryFoundByTheWalk_MatchesDuff(string[] options) =>
        await AssertMatchesDuffAsync([.. options, "-r", "same.txt", "tree"]);

    [TestMethod]
    [DataRow(new string[] { })]
    [DataRow(new[] { "-H" })]
    [DataRow(new[] { "-L" })]
    [DataRow(new[] { "-P" })]
    public async Task LinkToAFileNamedAsOperand_MatchesDuff(string[] options) =>
        await AssertMatchesDuffAsync([.. options, "link.txt", "copy.txt"]);

    [TestMethod]
    [DataRow(new string[] { })]
    [DataRow(new[] { "-p" })]
    public async Task HardLink_MatchesDuff(string[] options) =>
        await AssertMatchesDuffAsync([.. options, "same.txt", "hard.txt", "copy.txt"]);

    [TestMethod]
    [DataRow("same.txt")]
    [DataRow("hard.txt")]
    public async Task Physical_TheSameFileNamedTwice_MatchesDuff(string second) =>
        await AssertMatchesDuffAsync("-p", "same.txt", second);

    private async Task AssertMatchesDuffAsync(params string[] arguments)
    {
        string? duff = UpstreamEnvironment.Find("duff", System.Environment.GetEnvironmentVariable);
        if (duff is null)
        {
            Assert.Inconclusive($"duff is not installed: set {UpstreamEnvironment.VariableName("duff")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new LinkingProcessRunner(), duff, SnipExecutablePath)
                .RunAsync(new DifferentialCase(["duplicates"], arguments), Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"duff {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // The harness writes a fresh tree for each program and gives no other moment to add to it, so the links are made
    // just before each program starts.
    private sealed class LinkingProcessRunner : IProcessRunner
    {
        private readonly ChildProcessRunner runner = new();

        public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            string root = command.WorkingDirectory;
            Directory.CreateSymbolicLink(Path.Combine(root, "linkdir"), "target");
            Directory.CreateSymbolicLink(Path.Combine(root, "tree", "nested-link"), "../target");
            File.CreateSymbolicLink(Path.Combine(root, "link.txt"), "same.txt");

            // .NET 10 makes no hard links.
            ProcessResult linked = await runner.RunAsync(new ProcessCommand("/bin/ln", ["same.txt", "hard.txt"], root), cancellation);
            Assert.AreEqual(0, linked.ExitCode, "ln did not make the hard link.");
            return await runner.RunAsync(command, cancellation);
        }
    }
}
