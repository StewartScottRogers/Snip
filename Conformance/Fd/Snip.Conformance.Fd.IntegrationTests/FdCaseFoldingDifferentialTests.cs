using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on names with letters that have more forms than .NET's case folding knows, such as <c>ſ</c> for <c>s</c>, and
/// compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdCaseFoldingDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task LetterForms_MatchFd()
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        // ſ, ς, the Greek μ, ĸ (which has no uppercase form), the Kelvin sign, both Roman numerals and a letter past U+FFFF.
        string[] names = ["b\u017F", "d\u03C2", "j\u03BC", "b.\u017F", "c.\u03C3", "aA", "a\u0138", "a\u00B5", "m\u212A", "\u2160r", "\u2170t", "vv\U00010428", "w.\U00010428"];
        string[][] commandLines =
        [
            ["s"], ["\u03C3"], ["\u00B5"], ["(?i)\u03A3"], ["-e", "s"], ["-e", "S"], ["-e", "\u03A3"], ["(?i)^\\w\\p{Lu}$"], ["^\\w\\p{Lu}$", "-i"],
            ["\u2170|s"], ["\u2160|s"], ["S", "-i"], ["k"], ["K", "-i"], ["s", "-F"], ["b\u017F", "-F"], ["bs", "--exact"], ["j\u00B5", "--exact"], ["[r-t]$"],
            ["[^s]$", "-i"], ["(?-i)s"], ["s", "-s"], ["\U00010400", "-i"], ["\U00010428"], ["vv\U00010400+$", "-i"], ["-e", "\U00010400"], ["*s", "-g", "-i"],
            ["/b\u017F$", "-p", "-i"],
        ];

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-folding-");
        try
        {
            string root = temporary.CreateSubdirectory("tree").FullName;
            foreach (string name in names)
            {
                await File.WriteAllTextAsync(Path.Join(root, name), "x", TestContext.CancellationToken);
            }

            foreach (string[] arguments in commandLines)
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root);

                string shown = $"fd {string.Join(' ', arguments)}\n{ProcessResultComparer.DescribeDifferences(upstream, snip)}";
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

    private static string[] SortedLines(ReadOnlyMemory<byte> output) => [.. Encoding.UTF8.GetString(output.Span).Split('\n').Order(StringComparer.Ordinal)];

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
