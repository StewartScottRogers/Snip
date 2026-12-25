using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>--format</c>, <c>--path-separator</c> and
/// <c>--strip-cwd-prefix</c>, and compares exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>fd's result order is not stable, so every case prints at most one result.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdPrintingOptionsDifferentialTests
{
    private const string EveryPlaceholder = "{}|{/}|{//}|{.}|{/.}";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Format_MatchesFd() => await AssertMatchFdAsync(null,
    [
        ["--format", EveryPlaceholder, "^b"],
        ["--format", EveryPlaceholder, "^b", "-0"],
        ["--format", EveryPlaceholder, "^b", "-a"],
        ["--format", EveryPlaceholder, "^b", "--color", "always"],
        ["--format", EveryPlaceholder, "^b", "sub//deep/.."],
        ["--format", EveryPlaceholder, "deep"],
        ["--format", EveryPlaceholder, "dash"],
        ["--format", EveryPlaceholder, "^n"],
        ["--format", "{}}{{{}}}{/{}{x}\\n", "^b"],
        ["--format=", "^b"],
        ["--format", "-0", "^b"],
        ["--format"],
    ]);

    [TestMethod]
    public async Task PathSeparator_MatchesFd() => await AssertMatchFdAsync(null,
    [
        ["--path-separator", "+", "^b"],
        ["--path-separator", "+", "deep"],
        ["--path-separator", "+", "^b", "-0"],
        ["--path-separator", "+", "^b", "-a"],
        ["--path-separator", "+", "^b", "--color", "always"],
        ["--path-separator", "+", "deep", "--color", "always"],
        ["--path-separator", "+", "^b", "sub/./deep//.."],
        ["--path-separator", "+", "^b", "-0", "--format", EveryPlaceholder],
        ["--path-separator", "+", "^b", "-a", "--format", EveryPlaceholder],
        ["--path-separator", "+", "^b", "sub/./deep//..", "--format", EveryPlaceholder],
        ["--path-separator", "", "^b", "--format", EveryPlaceholder],
        ["--path-separator", "", "deep", "--color", "always"],
        ["--path-separator", "//", "^b"],
        ["--path-separator", "é", "^b", "--format", "{}"],
        ["--path-separator", "//", "^b", "nodir"],
        ["--path-separator", "//", "["],
        ["--path-separator", "-x"],
    ]);

    [TestMethod]
    public async Task StripCwdPrefix_MatchesFd() => await AssertMatchFdAsync(null,
    [
        ["--strip-cwd-prefix", "^b", "-0"],
        ["--strip-cwd-prefix", "dash", "-0"],
        ["--strip-cwd-prefix=auto", "^b", "-0"],
        ["--strip-cwd-prefix=never", "^b"],
        ["--strip-cwd-prefix=never", "^b", "--color", "always"],
        ["--strip-cwd-prefix=never", "^b", "--format", EveryPlaceholder],
        ["--strip-cwd-prefix", "^b", "-a"],
        ["--strip-cwd-prefix=", "^b"],
        ["--strip-cwd-prefix=Always", "^b"],
        ["--strip-cwd-prefix", "^b", "sub"],
        ["^b", "sub", "--strip-cwd-prefix", "--batch-size", "3"],
        ["-x", "a", ";", "^b", "sub", "--strip-cwd-prefix", "-X", "b"],
    ]);

    [TestMethod]
    [DataRow("-x")]
    [DataRow("-X")]
    public async Task BesideACommand_MatchesFd(string option)
    {
        string[] echo = OperatingSystem.IsWindows() ? ["cmd", "/c", "echo"] : ["echo"];

        await AssertMatchFdAsync(null,
        [
            ["^b", "--format", "{/}", option, .. echo],
            ["^b", "--strip-cwd-prefix", option, .. echo],
            ["dash", "--strip-cwd-prefix", option, .. echo],
            ["^b", "--strip-cwd-prefix=never", option, .. echo],
            ["^b", "--path-separator", "+", option, .. echo],
            ["^b", "--path-separator", "+", option, .. echo, "{.}"],
            ["^b", "sub/./deep//..", "--path-separator", "+", option, .. echo, "{//}"],
            ["^b", option, .. echo, "{}}"],
            ["^n", option, .. echo, "{.}"],
        ]);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("MINGW64")]
    public async Task Msystem_MatchesFd(string msystem) => await AssertMatchFdAsync(msystem,
    [
        ["^b"],
        ["deep", "--color", "always"],
        ["^b", "-0"],
        ["^b", "-a", "--format", EveryPlaceholder],
        ["^b", "--path-separator", "\\"],
    ]);

    // The fixture's folder is not the drive's root, so a separator after the drive would name another file.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task BareDrive_MatchesFd()
    {
        string drive = Path.GetTempPath()[..2];

        await AssertMatchFdAsync(null,
        [
            ["^b", drive],
            ["deep", drive],
            ["dash", drive],
            ["^b", drive, "-0"],
            ["^b", drive, "-a"],
            ["deep", drive, "--color", "always"],
            ["dash", drive, "--color", "always"],
            ["^b", drive, "--path-separator", "+"],
            ["^b", drive, "--format", EveryPlaceholder],
            ["dash", drive, "--format", EveryPlaceholder],
            ["dash", drive, "--format", EveryPlaceholder, "--path-separator", "+"],
            ["^b", drive + "sub"],
            ["^b", drive + "."],
            ["^b", drive + "..", "--format", EveryPlaceholder],
            ["dash", drive, "-x", "cmd", "/c", "echo", "{}", "{/}", "{//}", "{.}", "{/.}"],
            ["^b", drive, "-x", "cmd", "/c", "type"],
            ["^b", drive, "-X", "cmd", "/c", "type"],
        ]);
    }

    private async Task AssertMatchFdAsync(string? msystem, string[][] commandLines)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-printing-");
        try
        {
            DirectoryInfo root = temporary.CreateSubdirectory("tree");
            root.CreateSubdirectory(Path.Combine("sub", "deep"));
            foreach (string file in new[] { Path.Combine("sub", "b.rs"), "-dash.txt", "n{}m{.}.txt" })
            {
                await File.WriteAllTextAsync(Path.Combine(root.FullName, file), "x", TestContext.CancellationToken);
            }

            foreach (string[] arguments in commandLines)
            {
                ProcessResult upstream = await RunAsync(fd, arguments, temporary.FullName, root.FullName, msystem);
                ProcessResult snip = await RunAsync(SnipExecutablePath, ["find", .. arguments], temporary.FullName, root.FullName, msystem);

                string shown = "fd " + string.Join(' ', arguments);
                Assert.AreEqual(upstream.ExitCode, snip.ExitCode, shown);
                Assert.AreEqual(Encoding.UTF8.GetString(upstream.StandardError.Span), Encoding.UTF8.GetString(snip.StandardError.Span), shown);
                Assert.AreEqual(Encoding.UTF8.GetString(upstream.StandardOutput.Span), Encoding.UTF8.GetString(snip.StandardOutput.Span), shown);
            }
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private Task<ProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string home, string directory, string? msystem) =>
        new ChildProcessRunner().RunAsync(
            new ProcessCommand(executablePath, arguments, directory)
            {
                Environment = new Dictionary<string, string?>
                {
                    ["MSYSTEM"] = msystem,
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
