using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on Windows on files, folders and links whose names differ only by a dot or a space
/// at their end, and compares exit code, standard error and the lines of standard output (ADR-0397).
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class FdExactNameDifferentialTests
{
    private const string Space = " ";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    private static readonly DateTime Old = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Young = new(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-t", "e", ".")]
    [DataRow("--changed-before", "2005-01-01")]
    [DataRow("--changed-within", "2005-01-01")]
    [DataRow("", "e" + Space)]
    [DataRow("", "d.")]
    [DataRow("-L", ".")]
    [DataRow("-a", "", "e" + Space)]
    [DataRow("-a", "", "d.")]
    [DataRow("-a", "", @"d.\")]
    public async Task FiltersAndFolders_MatchFd(params string[] arguments) =>
        await AssertMatchFdAsync([arguments], withLinks: false);

    [TestMethod]
    public async Task EveryFilterOnEveryFormOfEachFolder_MatchesFd()
    {
        string[][] filters =
        [
            ["-I"], ["-a"], ["-L"], ["-La"], ["-H"], ["-t", "e"], ["-t", "f"], ["-t", "d"], ["-L", "-t", "e"], ["-t", "l"], ["-S", "0b"], ["-S", "4b"],
            ["--changed-before", "2005-01-01"], ["-L", "--changed-before", "2005-01-01"], ["-L", "--show-errors"], ["--color=always"],
        ];
        string[] folders = ["e" + Space, "e" + Space + @"\", "d.", "n" + Space, "m.", "far", "ROOT", @"\\?\ROOT", @"\\?\ROOT\e" + Space, @"\\?\ROOT\d.", @"ROOT\e" + Space];
        string[][] commandLines = [.. from filter in filters from folder in folders select new[] { filter, ["", folder] }.SelectMany(part => part).ToArray()];

        await AssertMatchFdAsync(commandLines, withLinks: true);
    }

    [TestMethod]
    public async Task LinksBackToAFolderEndingInASpace_EndAndMatchFd() =>
        await AssertMatchFdAsync([["-L", ""], ["-L", "", "loop" + Space], ["-L", "--show-errors", "", "loop" + Space]], withLinks: true, withLoop: true);

    private static void WriteTree(string root, bool withLinks, bool withLoop)
    {
        string deep = @"far\" + new string('l', 120) + @"\" + new string('m', 120) + @"\n ";
        (string Name, string Text, DateTime Time)[] files =
        [
            ("a", "", Old), ("a.", "four", Young), ("b", "four", Young), ("b ", "", Old), ("c. ", "four", Young), ("c", "", Old), ("NUL", "", Old),
            (@"d\one", "1", Old), (@"d.\two", "22", Young), (@"e\one", "1", Old), (@"e \two", "22", Young), (@"e \z", "", Old), (@"e \z.", "4444", Young),
            (@"e \.fdignore", "hidden\n", Old), (@"e \hidden", "", Old), (@"n \alone", "", Old), (@"m.\alone", "", Old), (@"g\x", "1", Old),
            (deep + @"\end", "1", Young), (deep + @"\end.", "", Old),
        ];
        foreach ((string name, string text, DateTime time) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(root + name)! + @"\");
            File.WriteAllText(root + name, text);
            File.SetLastWriteTimeUtc(root + name, time);
        }

        Directory.CreateDirectory(root + @"g \");
        if (withLinks)
        {
            File.CreateSymbolicLink(root + "to-a.", "a");
            File.CreateSymbolicLink(root + "to-dot", "a.");
            File.CreateSymbolicLink(root + "gone.", "nothing");
            Directory.CreateSymbolicLink(root + "to-e", "e ");
        }

        if (withLoop)
        {
            Directory.CreateDirectory(root + "loop");
            Directory.CreateDirectory(root + @"loop \in \");
            Directory.CreateSymbolicLink(root + @"loop \in \up", root + "loop ");
        }
    }

    private static string[] SortedLines(ReadOnlyMemory<byte> output) => [.. Encoding.UTF8.GetString(output.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines, bool withLinks, bool withLoop = false)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-exact-");
        try
        {
            string root = temporary.CreateSubdirectory("tree").FullName;
            WriteTree(@"\\?\" + root + @"\", withLinks, withLoop);
            foreach (string[] arguments in commandLines.Select(line => line.Select(argument => argument.Replace("ROOT", root, StringComparison.Ordinal)).ToArray()))
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root);

                string shown = $"fd {string.Join(' ', arguments.Select(argument => $"\"{argument}\""))}\n{ProcessResultComparer.DescribeDifferences(upstream, snip)}";
                Assert.AreEqual(upstream.ExitCode, snip.ExitCode, shown);
                CollectionAssert.AreEqual(SortedLines(upstream.StandardError), SortedLines(snip.StandardError), shown);
                CollectionAssert.AreEqual(SortedLines(upstream.StandardOutput), SortedLines(snip.StandardOutput), shown);
            }
        }
        finally
        {
            // Only behind \\?\ does each name delete its own file.
            Directory.Delete(@"\\?\" + temporary.FullName, recursive: true);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string home, string directory) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?>
                {
                    ["MSYSTEM"] = null,
                    ["LS_COLORS"] = null,
                    ["NO_COLOR"] = null,
                    ["HOME"] = home,
                    ["USERPROFILE"] = home,
                    ["APPDATA"] = home,
                    ["XDG_CONFIG_HOME"] = null,
                },
            },
            TestContext.CancellationToken);
}
