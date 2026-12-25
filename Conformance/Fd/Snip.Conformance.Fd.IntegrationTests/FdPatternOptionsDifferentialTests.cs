using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>-s</c>, <c>-i</c>, <c>--regex</c>, <c>-F</c>, <c>--exact</c>,
/// <c>--and</c> and <c>-p</c>, and compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdPatternOptionsDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task LetterCase_MatchesFd() => await AssertMatchFdAsync(
    [
        ["B", "-s"], ["b", "--case-sensitive"], ["B", "-i"], ["B", "--ignore-case"], ["b", "-is"], ["b", "-si"], ["B", "-s", "-i"], ["B", "-i", "-s"],
        ["A*", "-g"], ["A*", "-g", "-i"], ["a*", "-g", "-s"], ["\\Abc"], ["[A-Z]bc"], ["Ⅳ"], ["ⅳ"], ["Σ"], ["Σ", "-F"], ["é"], ["É"],
    ]);

    [TestMethod]
    public async Task Syntax_MatchesFd() => await AssertMatchFdAsync(
    [
        ["a.b", "-g", "--regex"], ["a.b", "--regex", "-g"], ["a.b", "--regex"], ["a.b", "--regex", "-F"], ["a.b", "-F", "--regex"],
        ["a.b", "-F", "-g", "--regex"], ["a.b", "--literal"], ["a.b", "-F", "-F"], ["a.b", "--exact"], ["A.B", "--exact"], ["A.B", "--exact", "-i"],
        ["a.b", "--exact", "-s"], ["a", "--exact"], ["", "--exact"], ["", "-F"], ["", "-g"], ["a.b", "--regex", "--exact"],
        [".", "-F"], ["(", "-F"], ["[y]", "-F"], ["a b#c", "-F"], ["A B#C", "-F", "-i"], ["+$^{}~&-", "-F"], ["+$^{}~&-", "-F", "-i"], ["+$^{}~&-", "--exact"], ["X(Y", "-F", "-i"],
        ["^.$", "-F"], ["^b.rs$", "-F"], ["{a,x}*", "-g"], ["[ax].b", "-g"], ["a?b", "-g"],
    ]);

    [TestMethod]
    public async Task And_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--and", "b", "a"], ["--and", "b"], ["--and", "B", "a"], ["--and", "b", "A"], ["--and", "b", "A", "-i"], ["a", "--and", "b", "--and", "c"],
        ["a", "--and=b"], ["a", "--and", "-dash"], ["a", "--and", "--"], ["a", "--and="], ["", "--and", "b"], ["--and", ""],
        ["*b*", "--and", "a*", "-g"], ["*b*", "--and", "A*", "-g"], ["a", "--and", ".", "-F"], ["A", "--and", ".", "-F"],
        ["a.b", "--and", "a.b", "--exact"], ["a.b", "--and", "a", "--exact"], ["--and", "a/b"],
        ["--and", "(", "["], ["(", "--and", "["], ["[", "--and", "a"], ["a", "--and", "("], ["a", "--and", "[", "-g"], ["{a", "-g"], ["a}", "-g"], ["[z-a]", "-g"],
        [.. Enumerable.Repeat(new[] { "--and", "b" }, 1_000).SelectMany(part => part), "a"],
    ]);

    [TestMethod]
    public async Task FullPath_MatchesFd() => await AssertMatchFdAsync(
    [
        ["b.rs$", "-p"], ["^b", "--full-path"], ["tree.sub.b", "-p"], ["TREE.sub.b", "-p"], ["TREE.sub.b", "-p", "-i"], ["tree.sub.b", "-p", "sub"],
        ["tree/sub", "-p", "./sub"], ["tree.sub/Deep", "-p", "./sub/Deep"], ["tree.sub/./Deep", "-p", "./sub/./Deep"], ["tree.sub", "-p", "././sub"],
        ["tree...\\.tree", "-p", "../tree"], ["tree.sub", "-p", "sub/../sub"], ["tree.b.rs", "-p", "--strip-cwd-prefix"], ["sub.b", "-p", "--strip-cwd-prefix"],
        ["sub.b", "-p", "--strip-cwd-prefix=never"], ["^\\./", "-p", "--strip-cwd-prefix=never"], ["sub.b", "-p", "-0"], ["sub.b", "-p", "-a"],
        ["tree.-dash$", "-p"], ["tree.-dash$", "-p", "."], ["**/sub/*", "-p", "-g"], ["**/sub/**", "-p", "-g"], ["**/SUB/**", "-p", "-g"],
        ["**/SUB/**", "-p", "-g", "-i"], ["*/b.rs", "-p", "-g"], ["**/su?/b.rs", "-p", "-g"], ["**/su[b]/b.rs", "-p", "-g"], ["b.rs", "-p", "-g"],
        ["**/sub[/]b.rs", "-p", "-g"], ["**/sub[!x]b.rs", "-p", "-g"],
        ["ROOT/sub/b.rs", "-p", "--exact"], ["ROOT/SUB/B.RS", "-p", "--exact", "-i"], ["ROOT/sub/b.rs", "-p", "-F", "-a"], ["^b", "-p", "ROOT/sub"],
        ["sub", "-p", "--and", "b\\.rs"], ["sub", "-p", "-e", "rs"], ["a/b", "-p"], ["/", "-p"],
    ]);

    [TestMethod]
    public async Task RefusedPatterns_MatchFd() => await AssertMatchFdAsync(
    [
        ["a/b"], ["a/b", "-g"], ["a/b", "-F"], ["a/b", "--exact"], ["a/b", "--and", "c/d"], ["--and", "a/b", "x"], ["a/b", "nodir"],
        ["a/b", "--path-separator", "xx"], ["a/b", "--changed-within", "zz"], ["sub\\Deep"], ["sub\\\\Deep"], ["sub\\b.rs"], ["a", "--and", "sub\\Deep"],
        ["^\\.dot"], ["^\\.dot", "-H"], ["^\\.dot", "-u"], ["\\A\\.dot"], ["(?m)^\\.dot"], ["^.dot"], [".dot*", "-g"], [".dot", "--exact"], [".dot", "-F"], ["a", "--and", "^\\.dot"],
        ["^\\.dot", "--and", "("], ["^\\.dot", "--changed-within", "zz"],
    ]);

    [TestMethod]
    public async Task UsageErrors_MatchFd() => await AssertMatchFdAsync(
    [
        ["a", "-F", "--exact"], ["a", "--exact", "-F"], ["a", "-g", "-F"], ["a", "-F", "-g"], ["a", "-g", "--exact"], ["a", "--exact", "-g"],
        ["a", "-F", "-g", "--exact"], ["a", "-g", "--exact", "-F"], ["a", "--exact", "-F", "-g"], ["a", "-F", "--exact", "-g", "-H"], ["-F", "-g", "-F"],
        ["--exact", "-F", "-g", "--exact"], ["a", "--exact", "-F", "-g", "--regex"], ["a", "--regex", "-g", "-F"], ["a", "-g", "--regex", "-F", "--exact"],
        ["a", "-s", "-i", "-F", "-g"], ["a", "-i", "-s", "-F", "-g"], ["a", "-s", "-F", "-g", "-s"], ["a", "--and", "x", "-F", "-g", "--and", "y"], ["a", "-p", "-F", "-g"],
        ["-F", "-g", "-x", "a", ";", "-X", "b"], ["-x", "a", ";", "-X", "b", ";", "-F", "-g"], ["-F", "-g", "--strip-cwd-prefix", "a", "b"],
        ["a", "--and"], ["b", "--regex=x"], ["--full-path=1"], ["-s=x"], ["-Fsx"], ["--exac"], ["--an", "b"], ["--literl"], ["--ful"], ["-g", "--rege"], ["-s", "--ignore-cas"],
        ["a", "-F", "-s", "-i", "--nope"], ["a", "-g", "--regex", "--nope"], ["a", "--and", "x", "-p", "--nope"],
    ]);

    // The fixture's folder is not the drive's root, so a separator after the drive would name another file.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task FullPathBelowADrive_MatchesFd()
    {
        string drive = Path.GetTempPath()[..2];

        await AssertMatchFdAsync(
        [
            ["sub.b", "-p", drive], ["^" + drive + "sub", "-p", drive], ["^" + drive + "sub", "-p", "-a", drive], ["tree.sub.b", "-p", "-a", drive], ["^" + drive + "sub", "-p", drive + "sub"],
            ["^" + drive + "\\.", "-p", drive + "."], ["sub.b", "-p", drive, "--strip-cwd-prefix"], ["**\\sub\\*", "-p", "-g"], ["**/sub[\\]b.rs", "-p", "-g"],
            ["^" + drive + ".*b.rs", "-p", "ROOT\\sub"], ["^.:/.*b.rs", "-p", "ROOT/sub"], ["^\\\\\\\\\\?", "-p", @"\\?\ROOT\sub"], ["^\\\\\\\\\\?", "-p", "-a", @"\\?\ROOT\sub"],
        ]);
    }

    // On Windows such a name holds half of a surrogate pair.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task FixedStringsInANameThatIsNotValidUnicode_MatchFd() => await AssertMatchFdAsync(
        [["z.(", "-F"], ["Z.(", "-F", "-i"], ["sz", "-F"], ["\uFFFD", "-F"], ["s", "--and", "z.(", "-F"]], badName: "s\ud800z.(x");

    private static string[] SortedLines(ReadOnlyMemory<byte> output) => [.. Encoding.UTF8.GetString(output.Span).Split('\n', '\0').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines, string? badName = null)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-patterns-");
        try
        {
            string root = temporary.CreateSubdirectory("tree").FullName;
            Directory.CreateDirectory(Path.Join(root, "sub", "Deep"));
            string[] names = ["a.b", "axb", "abc", "x(y", "x[y]z", "a b#c", "+$^{}~&-", "-dash", ".dot", "Ⅳr", "ⅳs", "Σx", "éa", Path.Join("sub", "b.rs"), Path.Join("sub", "Deep", "C.TXT")];
            foreach (string name in badName is null ? names : [.. names, badName])
            {
                await File.WriteAllTextAsync(Path.Join(root, name), "x", TestContext.CancellationToken);
            }

            foreach (string[] arguments in commandLines.Select(line => line.Select(argument => WithRoot(argument, root)).ToArray()))
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root);

                string shown = $"fd {string.Join(' ', arguments.Select(argument => $"\"{argument}\"").Take(20))}\n{ProcessResultComparer.DescribeDifferences(upstream, snip)}";
                Assert.AreEqual(upstream.ExitCode, snip.ExitCode, shown);
                Assert.AreEqual(Encoding.UTF8.GetString(upstream.StandardError.Span), Encoding.UTF8.GetString(snip.StandardError.Span), shown);
                CollectionAssert.AreEqual(SortedLines(upstream.StandardOutput), SortedLines(snip.StandardOutput), shown);
            }
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    /// <summary>Puts the tree's own path in place of <c>ROOT/</c>, with the platform's separators after it.</summary>
    private static string WithRoot(string argument, string root) =>
        argument.StartsWith("ROOT/", StringComparison.Ordinal)
            ? Path.Join(root, argument[5..].Replace('/', Path.DirectorySeparatorChar))
            : argument.Replace("ROOT", root, StringComparison.Ordinal);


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
