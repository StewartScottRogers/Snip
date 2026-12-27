using Snip.Ignore;

namespace Snip.Ripgrep;

/// <summary>Search paths with <c>..</c> after a link (ADR-0494). Expected texts were measured on rg 16.0.0 on Linux.</summary>
[TestClass]
public sealed class RipgrepSearchRootParentTests
{
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_ParentOfALinkIntoASubfolder_SearchesTheFolderAboveTheTargetAndShowsThePathAsGiven()
    {
        using RipgrepFixture fixture = LinkedTree();

        RunResult found = fixture.Run("--sort path needle link/..");

        Assert.AreEqual(new RunResult(0, "link/../f.txt:needle dir\nlink/../sub/s.txt:needle sub\n", string.Empty), found);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("needle link/../f.txt", "needle dir\n")]
    [DataRow("-f link/../patterns link/../f.txt", "needle dir\n")]
    [DataRow("--ignore-file link/../skip --sort path needle link/..", "link/../f.txt:needle dir\n")]
    public void Run_FileNamedThroughTheParentOfALink_IsTheOneTheSystemReaches(string arguments, string output)
    {
        using RipgrepFixture fixture = LinkedTree();
        fixture.Write("dir/patterns", "needle\n");
        fixture.Write("dir/skip", "sub\npatterns\n");

        Assert.AreEqual(new RunResult(0, output, string.Empty), fixture.Run(arguments));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("missing/..", "No such file or directory (os error 2)")]
    [DataRow("dir/f.txt/..", "Not a directory (os error 20)")]
    public void Run_PathTheSystemReachesNothingBy_IsReportedAndNothingElseIsSearched(string path, string reason)
    {
        using RipgrepFixture fixture = LinkedTree();

        RunResult found = fixture.Run("needle " + path);

        Assert.AreEqual(new RunResult(2, string.Empty, $"rg: {path}: IO error for operation on {path}: {reason}\n"), found);
    }

    [TestMethod]
    public void Run_PathTheSystemReachesElsewhere_IsWalkedThereWithTheRulesThereAndShownAsGiven()
    {
        using RipgrepFixture fixture = ReroutedTree("elsewhere");
        fixture.Write("elsewhere/.ignore", "skipped.txt\n");
        fixture.Write("elsewhere/kept.txt", "needle\n");
        fixture.Write("elsewhere/skipped.txt", "needle\n");

        RunResult found = fixture.Run("--sort path needle up/.. src");

        Assert.AreEqual(0, found.ExitCode, found.Error);
        Assert.AreEqual(Path.Join("up/..", "kept.txt") + ":needle\n", found.Output);
    }

    [TestMethod]
    public void Run_PathTheSystemReachesNothingByAmongOthers_ReportsTheSystemsError()
    {
        using RipgrepFixture fixture = ReroutedTree(reached: null);

        RunResult found = fixture.Run("--files up/.. src/sub");

        Assert.AreEqual(2, found.ExitCode);
        StringAssert.StartsWith(found.Error, "rg: up/..: ");
        StringAssert.EndsWith(found.Error, "(os error 2)\n");
        Assert.AreEqual(Path.Join("src/sub", "deep.txt") + "\n", found.Output);
    }

    private static RipgrepFixture LinkedTree()
    {
        RipgrepFixture fixture = new();
        fixture.Write("dir/f.txt", "needle dir\n");
        fixture.Write("dir/sub/s.txt", "needle sub\n");
        fixture.Write("beside.txt", "needle beside\n");
        Directory.CreateSymbolicLink(Path.Join(fixture.Root, "link"), "dir/sub");
        return fixture;
    }

    // A machine of Linux's kind, on which the system resolves every path with ".." to one folder of the fixture, or to nothing.
    private static RipgrepFixture ReroutedTree(string? reached)
    {
        RipgrepFixture fixture = new();
        string? real = reached is null ? null : Path.Join(fixture.Root, reached);
        fixture.Environment = fixture.Environment with
        {
            IsWindows = false,
            IgnoreFiles = new RealPathIgnoreFiles(fixture.Environment.IgnoreFiles, path => path.EndsWith("..", StringComparison.Ordinal) ? real : path),
            FailureOfPath = _ => new IOException("No such file or directory", 2),
        };
        return fixture;
    }

    private sealed class RealPathIgnoreFiles(IIgnoreFileSystem files, Func<string, string?> findRealPath) : IIgnoreFileSystem
    {
        public bool Exists(string path) => files.Exists(path);

        public byte[]? ReadFile(string path) => files.ReadFile(path);

        public byte[]? ReadNamedFile(string path) => files.ReadNamedFile(path);

        public string? FindRealPath(string path) => findRealPath(path);
    }
}
