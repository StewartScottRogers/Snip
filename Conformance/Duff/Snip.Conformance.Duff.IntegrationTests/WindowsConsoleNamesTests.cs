using System.Runtime.Versioning;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Duff;

/// <summary>
/// Runs <c>snip duplicates</c> in a Windows pseudo-console on names with control characters, which it writes as text there (ADR-0415).
/// duff has no Windows build to compare with.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[SupportedOSPlatform("windows")]
public sealed class WindowsConsoleNamesTests
{
    // Windows allows DEL and C1 controls in a name, but no C0 control; the missing file's name has one all the same.
    private const string Name = "c1\u009b31m\u007f";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder().AddFile("a.txt", "same").AddFile(Name, "same");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Names_AtAWindowsConsole_AreTextOnBothStreams()
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            ProcessCommand command = new(Path.Combine(AppContext.BaseDirectory, "snip.exe"), ["duplicates", "-f", "%n", "a.txt", Name, "-l", "\u001b[2J"], directory);
            await using ConPtySession session = ConPtySession.Start(command, new TerminalSize(Columns: 80, Rows: 10));

            Assert.IsTrue(await session.WaitForExitAsync(Patience, TestContext.CancellationToken));
            PtyResult result = await session.CollectResultAsync([], wasKilled: false);

            Assert.AreEqual(0, result.ExitCode);
            string[] rows = [.. Enumerable.Range(0, 4).Select(row => result.PrimaryFrame.RowText(row).TrimEnd())];
            CollectionAssert.AreEqual(new[] { @"duff: Ignoring invalid sample limit \x1B[2J", "2", "a.txt", @"c1\x9B31m\x7F" }, rows);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
