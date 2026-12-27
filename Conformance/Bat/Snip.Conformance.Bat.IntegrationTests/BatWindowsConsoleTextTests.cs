using System.Runtime.Versioning;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 in a Windows pseudo-console whose code page is 437, on text that code page lacks
/// (ADR-0485). What is compared is the screen, since the console rewrites the bytes. The pseudo-console is the test's own, so the
/// computer's console is left alone.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[SupportedOSPlatform("windows")]
public sealed class BatWindowsConsoleTextTests
{
    private const string ProgramVariable = "SNIP_CONFORMANCE_PROGRAM";

    private const int Rows = 12;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    // Japanese, an emoji (a surrogate pair), Greek and Cyrillic. -A writes them as \u{...} and adds a sign for the line feed, which the code page lacks too.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("a.txt", "\u65E5\u672C\u8A9E \U0001F642 \u03BB \u0416\n")
        .AddFile("empty.conf", string.Empty);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("--color=never", "--style=numbers", "\u65E5\u672C\u8A9E")]
    [DataRow("--color=always", "--style=plain", "\u65E5\u672C\u8A9E")]
    [DataRow("-A", "--style=plain", "\u240A")]
    public async Task Text_OutsideTheCodePage_IsShownAsBatShowsIt(string first, string second, string shown)
    {
        string? bat = UpstreamEnvironment.Find("bat", Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")}.");
        }

        string[] arguments = ["--paging=never", "--theme=ansi", "--decorations=always", first, second, "a.txt"];
        string[] bats = await RunAsync(bat, arguments);
        string[] snips = await RunAsync(Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["view", .. arguments]);

        Assert.Contains(shown, string.Join('\n', bats));
        CollectionAssert.AreEqual(bats, snips);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task CodePage_AfterARun_IsAsItWas()
    {
        string[] rows = await RunAsync(
            Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["view", "-pp", "a.txt", "&", "chcp"]);

        Assert.Contains("437", rows[1], string.Join('\n', rows));
    }

    // The arguments may go on to another command of cmd after an "&".
    private async Task<string[]> RunAsync(string program, string[] arguments)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-console-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            ProcessCommand command = new(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/d", "/c", "chcp", "437", ">nul", "&", $"%{ProgramVariable}%", .. arguments], directory)
            {
                Environment = new Dictionary<string, string?>
                {
                    [ProgramVariable] = $"\"{program}\"",
                    ["BAT_CONFIG_PATH"] = "empty.conf",
                    ["BAT_CONFIG_DIR"] = "no-config",
                    ["BAT_CACHE_PATH"] = "no-cache",
                    ["BAT_OPTS"] = null,
                    ["BAT_STYLE"] = null,
                    ["NO_COLOR"] = null,
                },
            };
            await using ConPtySession session = ConPtySession.Start(command, new TerminalSize(Columns: 60, Rows: Rows));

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
