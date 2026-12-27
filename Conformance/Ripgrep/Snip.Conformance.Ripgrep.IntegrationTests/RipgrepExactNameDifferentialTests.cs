namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 on Windows on files and folders whose names differ only by a dot or a space at
/// their end, and compares exit code, standard output and standard error byte for byte (ADR-0397).
/// </summary>
/// <remarks>Every run that walks has <c>--sort</c> or one thread, because rg's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class RipgrepExactNameDifferentialTests
{
    // Only behind \\?\ is each name written, and deleted, as it stands.
    private const string Exact = @"\\?\";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    private static readonly DateTime Old = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Young = new(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--sort", "path", ".", ".")]
    [DataRow("--sort", "path", ".", "e ")]
    [DataRow("--files", "e ")]
    [DataRow("--files", "--sort", "path", "--max-filesize", "1", ".")]
    [DataRow("--sort", "modified", ".", ".")]
    [DataRow("--sortr", "modified", "--files", ".")]
    [DataRow("--sort", "path", "-uuu", ".", "e ")]
    [DataRow("--sort", "path", "--max-filesize", "1", ".", "e ")]
    [DataRow("--sort", "path", ".", "d.")]
    [DataRow("--sort", "path", "--no-require-git", ".", ".")]
    [DataRow("--sort", "path", ".", "a.", "b ", @"e \two")]
    [DataRow("--sort", "path", ".", "g ")]
    public async Task NameEndingInASpaceOrADot_MatchesRg(params string[] arguments)
    {
        string? rg = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rg is null)
        {
            Assert.Inconclusive($"rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-rg-exact-");
        try
        {
            WriteTree(Exact + temporary.FullName);
            ProcessResult upstream = await RunAsync(rg, arguments, temporary.FullName);
            ProcessResult snip = await RunAsync(SnipExecutablePath, ["search", .. arguments], temporary.FullName);

            Assert.IsTrue(
                upstream.ExitCode == snip.ExitCode
                && upstream.StandardOutput.Span.SequenceEqual(snip.StandardOutput.Span)
                && upstream.StandardError.Span.SequenceEqual(snip.StandardError.Span),
                ProcessResultComparer.DescribeDifferences(upstream, snip));
        }
        finally
        {
            Directory.Delete(Exact + temporary.FullName, recursive: true);
        }
    }

    private static void WriteTree(string root)
    {
        (string Name, string Text, DateTime Time)[] files =
        [
            ("a", "", Old), ("a.", "four\n", Young), ("b", "bbb\n", Young), ("b ", "", Old), (@"d\one", "1\n", Young), (@"d.\two", "22\n", Old),
            (@"e\one", "1\n", Young), (@"e \two", "22\n", Old), (@"e \.ignore", "hidden\n", Old), (@"e \hidden", "h\n", Old),
            (@"g \.gitignore", "skip\n", Old), (@"g \skip", "s\n", Old), (@"g \kept", "k\n", Old), ("alone.", "lonely\n", Old),
        ];
        foreach ((string name, string text, DateTime time) in files)
        {
            string path = Path.Join(root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)! + @"\");
            File.WriteAllText(path, text);
            File.SetLastWriteTimeUtc(path, time);
        }
    }

    // rg reads no configuration of the user who runs the tests, and its standard input is a pipe it is not asked to read.
    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string directory) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?> { ["RIPGREP_CONFIG_PATH"] = null },
            },
            TestContext.CancellationToken);
}
