namespace Snip.Conformance.Eza;

/// <summary>
/// Runs <c>snip list --absolute</c> and the pinned eza on Windows on network, prefixed, dotted and drive-relative paths, and
/// compares exit code, standard output and standard error byte for byte (ADR-0493).
/// </summary>
/// <remarks>
/// A network path is this computer's own administrative share of the temporary directory's drive; where that cannot be read, its
/// cases end Inconclusive. In an argument <c>{dir}</c> is the temporary directory, which is also the working directory,
/// <c>{share}</c> the same directory through the share and <c>{drive}</c> its drive alone.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class EzaAbsolutePathDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-1", @"\\?\{dir}\shop")]
    [DataRow("-1", @"\\.\{dir}\shop")]
    [DataRow("-1d", @"\\.\{drive}\")]
    [DataRow("-1", @"{share}\shop")]
    [DataRow("-1d", @"{share}\shop\")]
    [DataRow("-1d", @"{share}\shop.")]
    [DataRow("-1d", "shop.")]
    [DataRow("-1", "shop.")]
    [DataRow("-1R", "shop.")]
    [DataRow("-T", "shop.")]
    [DataRow("-1", "shop./sub")]
    [DataRow("-1", "shop/a.csv ")]
    [DataRow("-1", "shop/a.csv.")]
    [DataRow("-1d", "shop/")]
    [DataRow("-1d", "shop ")]
    [DataRow("-1d", @"{dir}\shop\..\shop\.\")]
    [DataRow("-1d", "{drive}")]
    [DataRow("-1", "{drive}")]
    [DataRow("-T", "{drive}")]
    [DataRow("-1R", "{drive}shop")]
    [DataRow("-1d", @"{drive}shop\..\..")]
    [DataRow("-1d", "{drive}.")]
    public async Task Path_UnderAbsolute_MatchesEza(string view, string path)
    {
        await CompareAsync(path, argument => [view, "--absolute=on", argument]);
        await CompareAsync(path, argument => [view, "--absolute=follow", argument]);
    }

    [TestMethod]
    [DataRow("-1", "{drive}")]
    [DataRow("-1R", "{drive}")]
    [DataRow("-T", "{drive}shop")]
    public async Task DriveRelativeDirectory_ListsItsOwnEntries(string view, string path) =>
        await CompareAsync(path, argument => [view, argument]);

    [TestMethod]
    [DataRow(@"{share}\shop")]
    [DataRow(@"\\.\{dir}\shop")]
    public async Task Hyperlink_ToAPrefixedPath_MatchesEza(string path) =>
        await CompareAsync(path, argument => ["-1", "--hyperlink=always", argument]);

    private async Task CompareAsync(string path, Func<string, string[]> argumentsFor)
    {
        string? eza = UpstreamEnvironment.Find("eza", Environment.GetEnvironmentVariable);
        if (eza is null)
        {
            Assert.Inconclusive($"eza is not installed: set {UpstreamEnvironment.VariableName("eza")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-eza-absolute-");
        try
        {
            Directory.CreateDirectory(Path.Join(temporary.FullName, "shop", "sub"));
            File.WriteAllText(Path.Join(temporary.FullName, "shop", "a.csv"), "1");
            File.WriteAllText(Path.Join(temporary.FullName, "shop", "sub", "b"), "22");

            string drive = temporary.FullName[..2];
            string share = $@"\\localhost\{drive[0]}${temporary.FullName[2..]}";
            if (path.Contains("{share}", StringComparison.Ordinal) && !Directory.Exists(share))
            {
                Assert.Inconclusive("This computer's administrative share cannot be read.");
            }

            string[] arguments = argumentsFor(path.Replace("{dir}", temporary.FullName).Replace("{share}", share).Replace("{drive}", drive));
            ProcessResult upstream = await RunAsync(eza, arguments, temporary.FullName);
            ProcessResult snip = await RunAsync(SnipExecutablePath, ["list", .. arguments], temporary.FullName);

            Assert.IsTrue(
                upstream.ExitCode == snip.ExitCode
                && upstream.StandardOutput.Span.SequenceEqual(snip.StandardOutput.Span)
                && upstream.StandardError.Span.SequenceEqual(snip.StandardError.Span),
                string.Join(' ', arguments) + "\n" + ProcessResultComparer.DescribeDifferences(upstream, snip));
        }
        finally
        {
            temporary.Delete(recursive: true);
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
