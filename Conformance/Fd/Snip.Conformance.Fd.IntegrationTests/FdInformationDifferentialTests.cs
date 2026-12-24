using System.Runtime.Versioning;
using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>-h</c>, <c>--help</c>, <c>-V</c> and <c>--version</c> through <c>snip find</c> and the pinned fd 10.5.2, to a pipe and to a
/// terminal, and compares what both print (ADR-0338).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FdInformationDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The first screen of a program just built can take a minute, while the virus scanner reads it.
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromMinutes(3);

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder().AddFile("one.txt", "one\n");

    // What decides the width and the colour; each case sets its own.
    private static readonly string[] LayoutVariables = ["COLUMNS", "LINES", "TERM", "NO_COLOR", "CLICOLOR", "CLICOLOR_FORCE", "CI", "MSYSTEM"];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--help")]
    [DataRow("-h")]
    [DataRow("--version")]
    [DataRow("-V")]
    [DataRow("-hV")]
    [DataRow("-Vh")]
    [DataRow("--help", "-h")]
    [DataRow("-H", "one", "-h")]
    [DataRow("-c", "always", "--help")]
    [DataRow("--help", "--nope")]
    [DataRow("--nope", "--help")]
    [DataRow("-hz")]
    [DataRow("-zh")]
    [DataRow("-e", "--help")]
    [DataRow("--help", "-e")]
    [DataRow("-d", "x", "-h")]
    [DataRow("one", "", "--help")]
    [DataRow("--", "--help")]
    [DataRow("--", "-V")]
    [DataRow("-x", "git", "--version", ";", "--help")]
    [DataRow("one", "-x", "git", "--version")]
    [DataRow("-x", "git", ";", "-X", "git", ";", "-h")]
    [DataRow("--help=x")]
    [DataRow("--version=")]
    [DataRow("--hel")]
    [DataRow("-h=x")]
    public async Task InformationOption_AmongOtherArguments_MatchesFd(params string[] arguments) => await AssertPipedMatchesFdAsync(arguments, []);

    [TestMethod]
    [DataRow("COLUMNS=0")]
    [DataRow("COLUMNS=13")]
    [DataRow("COLUMNS=40")]
    [DataRow("COLUMNS=87")]
    [DataRow("COLUMNS=88")]
    [DataRow("COLUMNS=200")]
    [DataRow("COLUMNS=x")]
    [DataRow("CLICOLOR_FORCE=1")]
    [DataRow("CLICOLOR_FORCE=0", "CLICOLOR=0")]
    [DataRow("CLICOLOR_FORCE=1", "NO_COLOR=1")]
    [DataRow("CLICOLOR=1", "CI=1")]
    public async Task Help_InAnEnvironment_MatchesFd(params string[] environment)
    {
        await AssertPipedMatchesFdAsync(["-h"], environment);
        await AssertPipedMatchesFdAsync(["--help"], environment);
        await AssertPipedMatchesFdAsync(["-V"], environment);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    [DoNotParallelize]
    [DataRow(120, true)]
    [DataRow(97, true)]
    [DataRow(50, true)]
    [DataRow(45, true, "COLUMNS=80")]
    [DataRow(120, true, "COLUMNS=40")]
    [DataRow(120, true, "TERM=xterm", "NO_COLOR=")]
    [DataRow(120, false, "TERM=dumb")]
    [DataRow(120, true, "TERM=dumb", "CLICOLOR=1")]
    [DataRow(120, true, "TERM=dumb", "CI=1")]
    [DataRow(120, false, "NO_COLOR=1")]
    [DataRow(120, false, "CLICOLOR=0")]
    public async Task ShortHelp_AtATerminal_ShowsTheScreenFdShows(int columns, bool coloured, params string[] environment)
    {
        string fd = FindFd();
        TerminalSize size = new(columns, Rows: 120);

        ScreenFrame expected = await ShowAsync(fd, ["-h"], size, environment);
        ScreenFrame actual = await ShowAsync(SnipExecutablePath, ["find", "-h"], size, environment);

        Assert.Contains("Print version", expected.ToString());
        Assert.AreEqual(expected.ToString(), actual.ToString());
        Assert.IsTrue(expected.Equals(actual), "The texts are the same, but not their styles.");
        Assert.AreEqual(coloured, HasStyle(expected));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DoNotParallelize]
    [DataRow(40)]
    [DataRow(60, "COLUMNS=80")]
    [DataRow(200, "COLUMNS=40")]
    public async Task Help_ToAFileWithATerminalAsStandardError_WrapsAtTheTerminalsWidthAsFd(int columns, params string[] environment)
    {
        string fd = FindFd();
        if (PtyDriver.FindUnavailableReason() is string reason)
        {
            Assert.Inconclusive(reason);
        }

        PtyDriver driver = new(new TerminalSize(columns, Rows: 30));
        foreach (string option in new[] { "-h", "--help" })
        {
            PtyResult expected = await RunAsync(driver, fd, [option], environment);
            PtyResult actual = await RunAsync(driver, SnipExecutablePath, ["find", option], environment);

            Assert.AreEqual(0, expected.ExitCode);
            Assert.AreEqual(0, actual.ExitCode);
            Assert.AreEqual(Encoding.UTF8.GetString(expected.StandardOutput.Span), Encoding.UTF8.GetString(actual.StandardOutput.Span));
        }
    }

    private static bool HasStyle(ScreenFrame frame)
    {
        ScreenFrame plain = new(frame.Size);
        for (int row = 0; row < frame.Size.Rows; row++)
        {
            for (int column = 0; column < frame.Size.Columns; column++)
            {
                if (frame[row, column].Style != plain[row, column].Style)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string FindFd()
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        return fd;
    }

    private static Dictionary<string, string?> EnvironmentWith(string[] settings)
    {
        Dictionary<string, string?> environment = LayoutVariables.ToDictionary(name => name, _ => (string?)null);
        foreach (string[] setting in settings.Select(setting => setting.Split('=', 2)))
        {
            environment[setting[0]] = setting[1];
        }

        return environment;
    }

    private async Task AssertPipedMatchesFdAsync(string[] arguments, string[] environment)
    {
        string fd = FindFd();
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-");
        try
        {
            DifferentialCase differentialCase = new(["find"], arguments) { Environment = EnvironmentWith(environment) };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"fd {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private Task<PtyResult> RunAsync(PtyDriver driver, string program, string[] arguments, string[] environment) =>
        driver.RunAsync(
            new ProcessCommand(program, arguments, AppContext.BaseDirectory) { Environment = EnvironmentWith(environment) },
            new PtyScript { ExitTimeout = ExitTimeout },
            TestContext.CancellationToken);

    [SupportedOSPlatform("windows")]
    private async Task<ScreenFrame> ShowAsync(string program, string[] arguments, TerminalSize size, string[] environment)
    {
        ProcessCommand command = new(program, arguments, AppContext.BaseDirectory) { Environment = EnvironmentWith(environment) };
        await using ConPtySession session = ConPtySession.Start(command, size);
        Assert.IsTrue(await session.WaitForExitAsync(ExitTimeout, TestContext.CancellationToken), $"{program} did not end.");
        PtyResult result = await session.CollectResultAsync([], wasKilled: false);
        Assert.AreEqual(0, result.ExitCode);
        return result.PrimaryFrame;
    }
}
