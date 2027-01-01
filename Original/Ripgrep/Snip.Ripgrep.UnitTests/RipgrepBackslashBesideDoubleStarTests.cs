using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>Pins that <c>**\</c> in a glob is read as <c>**/</c> on Windows, as rg 16.0.0 reads it (ADR-0518).</summary>
[TestClass]
public sealed class RipgrepBackslashBesideDoubleStarTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_FilesWithAnIgnoreFileLineOfBackslashAfterDoubleStar_LeavesEveryFileOutOnWindows()
    {
        fixture.Write(".ignore", "**\\\n");

        RunResult result = fixture.Run("--files");

        Assert.AreEqual(string.Empty, result.Output);
        Assert.AreEqual(string.Empty, result.Error);
        Assert.AreEqual(1, result.ExitCode);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_SearchOfAFileWithSuchALineInANamedIgnoreFile_ReportsNoErrorOnWindows()
    {
        fixture.Write("named", "**\\\n");

        RunResult result = fixture.Run("--ignore-file named hello src/main.rs");

        Assert.AreEqual(string.Empty, result.Error);
        Assert.AreEqual(0, result.ExitCode);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-g")]
    [DataRow("--iglob")]
    public void Run_FilesWithASuchAGlobThatRejects_LeavesEveryFileOutOnWindows(string flag)
    {
        RunResult result = fixture.Run(["--files", flag, "!**\\"]);

        Assert.AreEqual(string.Empty, result.Output);
        Assert.AreEqual(string.Empty, result.Error);
        Assert.AreEqual(1, result.ExitCode);
    }

    [TestMethod]
    public void Run_SuchAGlobElsewhereThanOnWindows_IsAnError()
    {
        fixture.Environment = fixture.Environment with { IsWindows = false };

        RunResult result = fixture.Run(["--files", "-g", "**\\"]);

        Assert.AreEqual("rg: error parsing glob '**\\': dangling '\\'\n", result.Error);
        Assert.AreEqual(2, result.ExitCode);
    }

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 2)]
    public void Run_SuchAPreprocessorGlob_IsReadAsTheMachineReadsIt(bool isWindows, int expected)
    {
        // The glob leaves every file out, so the program is never started.
        fixture.Environment = fixture.Environment with { IsWindows = isWindows, Programs = new ExecutableResolver(isWindows: false, searchPath: null, isFile: _ => false) };

        RunResult result = fixture.Run(["--pre", "never-started", "--pre-glob", "!**\\", "hello", "src/sub/deep.txt"]);

        Assert.AreEqual(expected, result.ExitCode, result.Error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_TypeAddWithSuchAGlob_MatchesEveryFileOnWindows()
    {
        RunResult result = fixture.Run(["--files", "--type-add", "all2:**\\", "-t", "all2", "src"]);

        Assert.AreEqual(string.Empty, result.Error);
        Assert.AreEqual(2, result.Output.Count(character => character == '\n'), result.Output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_TypeAddWithSuchAGlob_IsAnErrorElsewhere()
    {
        RunResult result = fixture.Run(["--files", "--type-add", "all2:**\\", "-t", "all2", "src"]);

        StringAssert.Contains(result.Error, "dangling");
        Assert.AreEqual(2, result.ExitCode);
    }
}
