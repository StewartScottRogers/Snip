namespace Snip.Eza;

/// <summary>
/// <c>snip list</c>'s <c>--code</c> and <c>--loc</c> end to end, pinned to what eza 0.23.5 printed for the same tree:
/// <c>a.py</c> (1 line of code), <c>sub/b.py</c> (2), <c>sub/deep/c.rs</c> (4), <c>target/t.lua</c> (32), <c>n.txt</c>,
/// an empty directory and two entries with dot names.
/// </summary>
[TestClass]
public sealed class EzaCodeTests
{
    private static readonly char Separator = Path.DirectorySeparatorChar;

    [TestMethod]
    [DataRow("--code")]
    [DataRow("--code=both")]
    public void Run_CodeBoth_PrintsTheTable(string option)
    {
        using EzaFixture fixture = Tree();

        (int exitCode, string output, string error) = fixture.Run(option, fixture.PathOf("t"));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            " Language  Files  Lines  Code  Comments  Blanks  Code %\n"
            + " Lua           1     32    32         0       0   82.1%  ████████████████\n"
            + " Rust          1      4     4         0       0   10.3%  ██\n"
            + " Python        2      3     3         0       0    7.7%  █▌\n"
            + new string('─', 73) + "\n"
            + " Total         4     39    39         0       0  100.0%\n",
            output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("-a", "-L1")]
    [DataRow("-l", "-R")]
    [DataRow("-T", "-I*.py")]
    [DataRow("-d", "-D")]
    public void Run_CodeLinesWithListingOptions_CountsTheSame(params string[] options)
    {
        using EzaFixture fixture = Tree();

        (_, string output, _) = fixture.Run(["--code=lines", .. options, fixture.PathOf("t")]);

        Assert.AreEqual(
            " Language  Files  Lines  Code  Comments  Blanks\n"
            + " Lua           1     32    32         0       0\n"
            + " Rust          1      4     4         0       0\n"
            + " Python        2      3     3         0       0\n"
            + new string('─', 47) + "\n"
            + " Total         4     39    39         0       0\n",
            output);
    }

    [TestMethod]
    public void Run_CodePercent_PrintsTheShares()
    {
        using EzaFixture fixture = Tree();

        (_, string output, _) = fixture.Run("--code=percent", fixture.PathOf("t", "sub"));

        Assert.AreEqual(
            " Language  Files  Code %\n"
            + " Rust          1   66.7%  ████████████████\n"
            + " Python        1   33.3%  ████████\n"
            + new string('─', 42) + "\n"
            + " Total         2  100.0%\n",
            output);
    }

    [TestMethod]
    public void Run_CodeWithAMissingFile_ReportsItAndExitsTwo()
    {
        using EzaFixture fixture = Tree();

        (int exitCode, string output, string error) = fixture.Run("--code", fixture.PathOf("nosuch"), fixture.PathOf("t", "empty"));
        (int onlyMissingExitCode, string onlyMissingOutput, _) = fixture.Run("--code", fixture.PathOf("nosuch"));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("Nothing to count: no file --code could read is in a language it knows. In a directory it skips names that start with . and what git ignores.\n", output);
        Assert.EndsWith("(os error 2)\n", error);
        Assert.AreEqual(2, onlyMissingExitCode);
        Assert.AreEqual(string.Empty, onlyMissingOutput);
    }

    [TestMethod]
    public void Run_CodeWithNoNamesOnStandardInput_PrintsNothing()
    {
        using EzaFixture fixture = Tree();

        Assert.AreEqual((0, string.Empty, string.Empty), fixture.Run("--code"));
    }

    [TestMethod]
    [DataRow("--loc", "Language Code Code % Name\nPython      1   2.6% a.py\n-           -      - empty\n-           -      - n.txt\n-           -      - sub\n-           -      - target\n")]
    [DataRow("--loc=lines", "Language Code Name\nPython      1 a.py\n-           - empty\n-           - n.txt\n-           - sub\n-           - target\n")]
    [DataRow("--loc=percent", "Language Code % Name\nPython     2.6% a.py\n-             - empty\n-             - n.txt\n-             - sub\n-             - target\n")]
    public void Run_Loc_AddsTheColumnsOfTheMode(string option, string expected)
    {
        using EzaFixture fixture = Tree();

        (int exitCode, string output, _) = fixture.Run([.. OnlyCode, "-h", option, fixture.PathOf("t")]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Run_LocWithFilesAndADirectory_SharesEachListingsOwnCode()
    {
        using EzaFixture fixture = Tree();
        string sub = fixture.PathOf("t", "sub");

        (_, string output, _) = fixture.Run([.. OnlyCode, "--no-quotes", "--loc=percent", sub, fixture.PathOf("t", "a.py")]);

        Assert.AreEqual($"Python 100.0% {fixture.PathOf("t")}{Separator}a.py\n\n{sub}:\nPython 33.3% b.py\n-          - deep\n", output);
    }

    [TestMethod]
    public void Run_LocTree_SharesTheWholeTreesCodeWhateverTheLevel()
    {
        using EzaFixture fixture = Tree();

        (_, string output, _) = fixture.Run([.. OnlyCode, "--no-quotes", "--loc", "-T", "-L2", fixture.PathOf("t", "sub")]);

        Assert.AreEqual($"-      -     - {fixture.PathOf("t")}{Separator}sub\nPython 2 33.3% ├── b.py\n-      -     - └── deep\nRust   4 66.7%     └── c.rs\n", output);
    }

    [TestMethod]
    public void Run_LocWithoutLong_AddsNothing()
    {
        using EzaFixture fixture = Tree();

        Assert.AreEqual((0, "b.py\ndeep\n", string.Empty), fixture.Run("--loc", fixture.PathOf("t", "sub")));
    }

    private static string[] OnlyCode => ["-l", "--no-time", "--no-permissions", "--no-filesize", "--no-user"];

    private static EzaFixture Tree()
    {
        EzaFixture fixture = new();
        (string Path, int Lines)[] files =
        [
            ("a.py", 1), ("sub/b.py", 2), ("sub/deep/c.rs", 4), (".hid/h.go", 8), (".dot.js", 16), ("target/t.lua", 32), ("n.txt", 1),
        ];
        Directory.CreateDirectory(fixture.PathOf("t", "empty"));
        foreach ((string path, int lines) in files)
        {
            string full = fixture.PathOf(["t", .. path.Split('/')]);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, string.Concat(Enumerable.Repeat("x\n", lines)));
        }

        return fixture;
    }
}
