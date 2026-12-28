using System.IO.Compression;
using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 in a folder that holds programs of our own, which only print, and compares exit code,
/// standard output and standard error byte for byte: neither runs a program that is only there, nor a part of a file's name (ADR-0398).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepProgramStartDifferentialTests
{
    // The name fits cmd.exe's syntax, so that a wrongly quoted one runs ver.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("tool.bat", "@echo args [%*]\r\n")
        .AddFile("tool.cmd", "@echo args [%*]\r\n")
        .AddFile("one%OS%.bat", "@echo args [%*]\r\n")
        .AddFile("f^g.bat", "@echo args [%*]\r\n")
        .AddFile("100%/tool.bat", "@echo args [%*]\r\n")
        .AddFile("names/plain.txt", "body\n")
        .AddFile("names/a b.txt", "body\n")
        .AddFile("names/d&ver&e.txt", "body\n")
        .AddFile("names/c%OS%.txt", "body\n")
        .AddFile("names/p%.txt", "body\n")
        .AddFile("names/f^g.txt", "body\n")
        .AddFile("names/(h)!OS!,;='.txt", "body\n")
        .AddFile("names/-dash.txt", "body\n")
        .AddFile("one/a.gz", [0x1F, 0x8B, 0x08, 0x00])
        .AddFile("nul.rc", "--pre=C:\\snip-none\\pre\0x.exe\n")
        .AddFile("quote.rc", "--pre=C:\\snip-none\\pre.exe\" x\n")
        .AddFile("late/nul.gz", Compressed(Filler(20_000) + "hello\0nul\n" + Filler(100_000)));

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    // gzip writes 32 KiB at a time, and rg reads each of its writes whole. Without gzip both search the compressed bytes.
    [TestMethod]
    public async Task NulByteBehindTheFirstReads_PrintsNoMoreLinesThanRg() =>
        await AssertMatchesRgAsync(Environment.GetEnvironmentVariable("PATH")!, 0, "-z", "hello", "late/nul.gz");

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("tool.bat")]
    [DataRow("tool.cmd")]
    public async Task FileNamesGivenToABatchFile_RunNothing_MatchesRg(string program)
    {
        ProcessResult rg = await AssertMatchesRgAsync(".", 0, "--sort", "path", "--pre", program, "args", "names");

        string output = Encoding.UTF8.GetString(rg.StandardOutput.Span);
        StringAssert.Contains(output, @"args [""names\d&ver&e.txt""]");
        StringAssert.Contains(output, @"args [""names\c%OS%.txt""]");
        StringAssert.Contains(output, @"args [""names\f^g.txt""]");
    }

    // No file on Windows can have such a name, so rg gives it to nothing.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task QuotationMarkInAFileName_StartsNothing_MatchesRg() =>
        await AssertMatchesRgAsync(".", 2, "--pre", "tool.bat", "args", "names\\a\"&ver&\"b.txt");

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(".", "one%OS%.bat")]
    [DataRow(".", "f^g.bat")]
    [DataRow("100%", "tool.bat")]
    public async Task BatchFileWhosePathCmdWouldChange_IsRefused_MatchesRg(string searchPath, string program) =>
        await AssertMatchesRgAsync(searchPath, 2, "--pre", program, "args", @"names\plain.txt");

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("tool")]
    [DataRow("tool.bat")]
    [DataRow(@".\tool.bat")]
    public async Task BatchFileOfTheCurrentDirectoryOnly_IsNotFound_MatchesRg(string program) =>
        await AssertMatchesRgAsync("one", 2, "--pre", program, "args", @"names\plain.txt");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("/usr/bin:/bin", "planted", 2)]
    [DataRow("/usr/bin:/bin", "./planted", 0)]
    [DataRow("/usr/bin:/bin", "gzip", 1)]
    [DataRow(".:/usr/bin:/bin", "planted", 0)]
    [DataRow("/usr/bin:/bin:", "planted", 0)]
    [DataRow("/none", "planted", 2)]
    public async Task ProgramOfTheCurrentDirectory_RunsOnlyWhereRgRunsIt(string searchPath, string program, int exitCode) =>
        await AssertMatchesRgAsync(searchPath, exitCode, "--pre", program, "planted", "names/plain.txt");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("/usr/bin:/bin")]
    [DataRow(".:/usr/bin:/bin")]
    [DataRow("/none")]
    public async Task HostnameProgramOfTheCurrentDirectory_RunsOnlyWhereRgRunsIt(string searchPath) => await AssertMatchesRgAsync(
        searchPath, 0, "--hostname-bin", "hostname", "--hyperlink-format", "x://{host}{path}", "--color", "always", "-H", "-n", "body", "names/plain.txt");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("/usr/bin:/bin", 2)]
    [DataRow(".:/usr/bin:/bin", 0)]
    [DataRow("/none", 1)]
    public async Task DecompressionProgramOfTheCurrentDirectory_RunsOnlyWhereRgRunsIt(string searchPath, int exitCode) =>
        await AssertMatchesRgAsync(searchPath, exitCode, "-z", "planted", "one/a.gz");

    private static string Filler(int bytes) => string.Concat(Enumerable.Repeat("hello world filler filler filler\n", (bytes / 33) + 1));

    private static byte[] Compressed(string text)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionMode.Compress))
        {
            gzip.Write(Encoding.ASCII.GetBytes(text));
        }

        return compressed.ToArray();
    }

    // Only a configuration file can put a NUL, or a quote at the end of a name, into the program's path (ADR-0569).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("nul.rc")]
    [DataRow("quote.rc")]
    public async Task ProgramPathNoFileCanHave_StartsNothing_MatchesRg(string configuration) =>
        await AssertMatchesRgAsync(configuration, ".", 2, "body", @"names\plain.txt");

    private Task<ProcessResult> AssertMatchesRgAsync(string searchPath, int exitCode, params string[] arguments) =>
        AssertMatchesRgAsync(null, searchPath, exitCode, arguments);

    private async Task<ProcessResult> AssertMatchesRgAsync(string? configuration, string searchPath, int exitCode, params string[] arguments)
    {
        string? rg = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rg is null)
        {
            Assert.Inconclusive($"The pinned rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")} with Set-DifferentialEnvironment.ps1.");
        }

        // With NoDefaultCurrentDirectoryInExePath, which some shells set, Windows leaves the current directory out by itself.
        Dictionary<string, string?> environment = new()
        {
            ["PATH"] = searchPath,
            ["NoDefaultCurrentDirectoryInExePath"] = null,
            ["RIPGREP_CONFIG_PATH"] = configuration,
        };
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-ripgrep-program-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new PlantingRunner(new ChildProcessRunner()), rg, SnipExecutablePath).RunAsync(
                new DifferentialCase(["search"], arguments) { Environment = environment },
                Fixture,
                Path.Combine(temporary.FullName, "fixture"),
                TestContext.CancellationToken);
            Assert.AreEqual(exitCode, outcome.Upstream.ExitCode, Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span));
            Assert.IsTrue(outcome.IsMatch, $"rg {string.Join(' ', arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
            return outcome.Upstream;
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // The fixture's files may not be executed outside Windows, so the programs are written here.
    private sealed class PlantingRunner(IProcessRunner runner) : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            if (!OperatingSystem.IsWindows())
            {
                foreach (string name in new[] { "planted", "gzip", "hostname" })
                {
                    string path = Path.Combine(command.WorkingDirectory, name);
                    File.WriteAllText(path, "#!/bin/sh\necho planted\n");
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }
            }

            return runner.RunAsync(command, cancellation);
        }
    }
}
