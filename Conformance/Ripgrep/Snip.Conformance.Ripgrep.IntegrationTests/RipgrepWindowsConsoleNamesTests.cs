using System.Runtime.Versioning;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 in a Windows pseudo-console on names with the control characters Windows allows, DEL and C1
/// (ADR-0452). What is compared is the screen, since the console rewrites the bytes, and its code
/// page is UTF-8, since snip shows a character that another code page lacks as <c>?</c> (ADR-0141).
/// </summary>
[TestClass]
[TestCategory("Integration")]
[SupportedOSPlatform("windows")]
public sealed class RipgrepWindowsConsoleNamesTests
{
    private const string ProgramVariable = "SNIP_CONFORMANCE_PROGRAM";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("d/c1\u009b31m\u007f\u0085", "hit\n")
        .AddFile("d/kept\u00a0\u00e9", "hit\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("hit", "d")]
    [DataRow("--no-heading", "hit", "d")]
    [DataRow("-l", "hit", "d")]
    [DataRow("-c", "hit", "d")]
    [DataRow("--files", "d")]
    public async Task Names_AtAWindowsConsole_AreShownAsRgShowsThem(params string[] arguments)
    {
        string? rg = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rg is null)
        {
            Assert.Inconclusive($"rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")}.");
        }

        string[] sorted = ["--sort", "path", .. arguments];
        string[] rgs = await ShowAsync(rg, sorted);
        string[] snips = await ShowAsync(Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["search", .. sorted]);

        Assert.StartsWith("d\\c1\uFFFD31m\uFFFD\uFFFD", rgs[0]);
        CollectionAssert.AreEqual(rgs, snips);
    }

    private async Task<string[]> ShowAsync(string program, string[] arguments)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-rg-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            ProcessCommand command = new(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/d", "/c", "chcp", "65001", ">nul", "&", $"%{ProgramVariable}%", .. arguments], directory)
            {
                Environment = new Dictionary<string, string?> { [ProgramVariable] = $"\"{program}\"" },
            };
            await using ConPtySession session = ConPtySession.Start(command, new TerminalSize(Columns: 80, Rows: 10));

            Assert.IsTrue(await session.WaitForExitAsync(Patience, TestContext.CancellationToken));
            PtyResult result = await session.CollectResultAsync([], wasKilled: false);
            Assert.AreEqual(0, result.ExitCode);
            return [.. Enumerable.Range(0, 10).Select(row => result.PrimaryFrame.RowText(row).TrimEnd())];
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
