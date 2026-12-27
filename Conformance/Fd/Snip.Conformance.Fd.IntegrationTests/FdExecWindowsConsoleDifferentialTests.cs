using System.Runtime.Versioning;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fd;

/// <summary>
/// Compares which of its standard streams a program started by <c>snip find -x</c> or <c>-X</c> finds to be redirected with what it finds
/// under the pinned fd 10.5.2, both in a Windows pseudo-console of the test's own (ADR-0506).
/// </summary>
[TestClass]
[TestCategory("Integration")]
[SupportedOSPlatform("windows")]
public sealed class FdExecWindowsConsoleDifferentialTests
{
    private const int Rows = 8;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("only.txt", "x\n")
        .AddFile("probe.ps1", "\"$([Console]::IsInputRedirected) $([Console]::IsOutputRedirected) $([Console]::IsErrorRedirected)\"\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-j1", "-X")]
    [DataRow("-j1", "-x")]
    [DataRow("-j4", "-x")]
    public async Task TheCommandsStreams_InAConsole_MatchFds(string threads, string option)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        string[] arguments = ["^only", threads, option, "powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "probe.ps1"];
        string[] fds = await RunAsync(fd, arguments);
        string[] snips = await RunAsync(Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["find", .. arguments]);

        Assert.AreNotEqual(string.Empty, fds[0]);
        CollectionAssert.AreEqual(fds, snips, string.Join('\n', snips));
    }

    private async Task<string[]> RunAsync(string program, string[] arguments)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-console-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            await using ConPtySession session = ConPtySession.Start(new ProcessCommand(program, arguments, directory), new TerminalSize(Columns: 60, Rows: Rows));

            Assert.IsTrue(await session.WaitForExitAsync(Patience, TestContext.CancellationToken));
            PtyResult result = await session.CollectResultAsync([], wasKilled: false);
            Assert.AreEqual(0, result.ExitCode);
            return [.. Enumerable.Range(0, Rows).Select(row => result.PrimaryFrame.RowText(row).TrimEnd())];
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
