using Snip.Ignore;
using Snip.Walk;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Runs of <c>snip search --files</c> over paths that overlap or look alike, each of which keeps its own ignore rules (BL-958).
/// What rg 16.0.0 lists was measured on Windows.
/// </summary>
[TestClass]
public sealed class IgnoreRulesOfSeveralPathsTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-j1", false)]
    [DataRow("-j1", true)]
    [DataRow("-j4", false)]
    [DataRow("-j4", true)]
    public void Run_ABareDriveAndItsRoot_KeepTheirOwnRules(string threads, bool startsWithRoot)
    {
        string folder = Environment.CurrentDirectory;
        string drive = folder[..2];
        TwoFolders disk = new(folder, drive + "\\");
        using RipgrepFixture fixture = new();
        fixture.Environment = fixture.Environment with { WorkingDirectory = folder, Disk = disk, IgnoreFiles = disk };
        string[] paths = startsWithRoot ? [drive + "\\", drive] : [drive, drive + "\\"];

        RunResult result = fixture.Run(["--files", threads, .. paths]);

        Assert.AreEqual(string.Empty, result.Error);
        Assert.AreEqual($"{drive}\\below.txt\n{drive}top.txt", result.SortedOutput);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(@"\\?\")]
    [DataRow(@"\\.\")]
    public void Run_OneFolderInTwoForms_ReportsTheFileAboveItOnce(string prefix)
    {
        using RipgrepFixture fixture = new();
        string above = fixture.Write(".ignore", "{\n");

        RunResult result = fixture.Run(["--files", "-j1", prefix + Path.Join(fixture.Root, "docs"), "docs"]);

        Assert.AreEqual($@"rg: \\?\{above}: line 1: error parsing glob '{{': unclosed alternate group; missing '}}' (maybe escape '{{' with '[{{]'?)" + "\n", result.Error);
    }

    // As rg does, each path is shown as it was typed, and the rules and reports of the files above it use its real name (BL-959).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("--no-messages")]
    [DataRow("--debug")]
    public void Run_OneFolderInTwoLetterCases_AppliesTheRulesAboveBothAndReportsThemOnce(string option)
    {
        using RipgrepFixture fixture = new();
        string above = fixture.Write(".ignore", "{\n/area/out.txt\n");
        fixture.Write("area/in.txt", "x\n");
        fixture.Write("area/out.txt", "x\n");

        RunResult plain = fixture.Run(["--files", "-j1", "AREA", "area"]);
        RunResult result = fixture.Run(["--files", "-j1", option, "AREA", "area"]);

        Assert.AreEqual("AREA\\in.txt\narea\\in.txt", plain.SortedOutput);
        Assert.AreEqual(plain.SortedOutput, result.SortedOutput);
        Assert.HasCount(2, plain.Error.Split($@"\\?\{above}: line 1: "));
        Assert.HasCount(option == "--debug" ? 2 : 1, result.Error.Split($@"opened gitignore file: \\?\{above}" + "\n"));
    }

    // The outer walk goes into "a/b" with the rules of "a", which the path "a/b" does not have.
    [TestMethod]
    [DataRow("a", "a/b")]
    [DataRow("a/b", "a")]
    public void ParentOf_AFolderFoundInOnePathAndGivenAsAnother_KeepsTheRulesOfEach(string first, string second)
    {
        using RipgrepFixture fixture = new();
        fixture.Write("a/.ignore", "x.txt\n");
        fixture.Write("a/b/x.txt", "x\n");
        using StringWriter error = new();
        WalkSettings settings = new(new SearchPaths([first, second], IsImplicit: false, IsOneFile: false), 4, false, null, false, false);
        WalkedIgnoreRules rules = new(
            new IgnoreOptions { UseParentDirectories = false }, settings, fixture.Environment, new IgnoreErrorReport(new RipgrepMessages(new RipgrepErrorWriter(error, isTerminal: false), true, true), isWindows: true), log: null);
        string inner = RipgrepFixture.Native("a/b");
        string file = RipgrepFixture.Native("a/b/x.txt");

        foreach (string path in new[] { first, second })
        {
            rules.Enter(Folder(RipgrepFixture.Native(path), 0), reportsOwnFiles: true);
        }

        rules.Enter(Folder(inner, 1), reportsOwnFiles: true);

        Assert.AreEqual(IgnoreMatch.Ignored, rules.ParentOf(file, "x.txt", 2).Match("x.txt", isDirectory: false));
        Assert.AreEqual(IgnoreMatch.None, rules.ParentOf(file, "x.txt", 1).Match("x.txt", isDirectory: false));

        WalkEntry Folder(string path, int depth) =>
            new(path, Path.Join(fixture.Root, path), Path.GetFileName(path), depth, FileAttributes.Directory, IsDirectory: true, IsLink: false);
    }

    /// <summary>A drive's current folder, which ignores <c>/below.txt</c>, and its root, which ignores <c>/top.txt</c>; both hold both files.</summary>
    private sealed class TwoFolders(string folder, string root) : IWalkFileSystem, IIgnoreFileSystem
    {
        public DirectoryItem Describe(string path) => new(path, FileAttributes.Directory, IsLink: false);

        public FollowedFile Follow(string path) => throw new NotSupportedException();

        public IEnumerable<DirectoryItem> List(string path) =>
            path == folder || path == root ? [File("below.txt"), File("top.txt")] : throw new DirectoryNotFoundException(path);

        public bool Exists(string path) => false;

        public byte[]? ReadFile(string path)
        {
            if (path == Path.Join(folder, ".ignore"))
            {
                return "/below.txt\n"u8.ToArray();
            }

            return path == Path.Join(root, ".ignore") ? "/top.txt\n"u8.ToArray() : null;
        }

        private static DirectoryItem File(string name) => new(name, FileAttributes.Normal, IsLink: false);
    }
}
