namespace Snip.Conformance.Eza;

/// <summary>
/// Runs <c>snip list</c> and the pinned eza on Windows on folders whose names differ only by a dot or a space at their end, and
/// compares exit code, standard output and standard error byte for byte (ADR-0397).
/// </summary>
/// <remarks>Every file has a neighbour under the name Windows opens: eza's mode column for a file that has none differs.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class EzaExactNameDifferentialTests
{
    // Only behind \\?\ is each name written, and deleted, as it stands.
    private const string Exact = @"\\?\";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-1", "d.", "e ")]
    [DataRow("-l", "--no-time", "e ")]
    [DataRow("-lR", "--no-time", ".")]
    [DataRow("-T", ".")]
    [DataRow("-lT", "--total-size", "--no-time", ".")]
    [DataRow("--absolute=on", "-1", "e ")]
    public async Task FolderEndingInASpaceOrADot_MatchesEza(params string[] arguments)
    {
        string? eza = UpstreamEnvironment.Find("eza", Environment.GetEnvironmentVariable);
        if (eza is null)
        {
            Assert.Inconclusive($"eza is not installed: set {UpstreamEnvironment.VariableName("eza")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-eza-exact-");
        try
        {
            WriteTree(Exact + temporary.FullName);
            ProcessResult upstream = await RunAsync(eza, arguments, temporary.FullName);
            ProcessResult snip = await RunAsync(SnipExecutablePath, ["list", .. arguments], temporary.FullName);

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
        foreach ((string name, string text) in new[] { (@"d\one", "1"), (@"d.\two", "22"), (@"e\one", "1"), (@"e \two", "22") })
        {
            string path = Path.Join(root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)! + @"\");
            File.WriteAllText(path, text);
        }
    }

    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string directory) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?> { ["EZA_COLORS"] = null, ["EXA_COLORS"] = null, ["LS_COLORS"] = null, ["NO_COLOR"] = null, ["COLUMNS"] = null, ["TIME_STYLE"] = null },
            },
            TestContext.CancellationToken);
}
