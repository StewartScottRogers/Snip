using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with <c>--follow</c>, <c>--show-errors</c> and <c>--one-file-system</c>. The expected bytes were
/// measured on fd 10.5.2 for Windows; results are in Snip's name order.
/// </summary>
[TestClass]
public sealed class FdFollowAndShowErrorsTests
{
    private static readonly char Separator = Path.DirectorySeparatorChar;

    private static readonly DateTimeOffset Now = new(2024, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-follow-").FullName;
        Directory.CreateDirectory(At("s"));
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow(new[] { "-L" })]
    [DataRow(new[] { "-L", "--show-errors" })]
    public void Run_FollowingALinkToNothing_ListsItEvenWhenIgnoredOrHidden(string[] options)
    {
        File.WriteAllText(At("s", ".ignore"), "ignored\n");
        File.CreateSymbolicLink(At("s", ".hidden"), "nowhere");
        File.CreateSymbolicLink(At("s", "broken"), "nowhere");
        File.CreateSymbolicLink(At("s", "ignored"), "nowhere");

        (int exitCode, string output, string error) = Run([.. options, ".", "s"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Shown("s/.hidden\ns/broken\ns/ignored\n"), output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow(1, true)]
    [DataRow(2, false)]
    public void VisitProblem_LinkToNothing_IsAResultFromTheMinimumDepthOn(int minimumDepth, bool isListed)
    {
        List<WalkEntry> listed = [];
        FdResultVisitor visitor = new(
            new(), FdEntryInspector.ForCurrentPlatform, new(false, false, true, false, root), minimumDepth, (entry, _) => listed.Add(entry), _ => Assert.Fail("reported"));

        visitor.VisitProblem(new WalkProblem(Shown("s/broken"), 1, WalkProblemKind.LinkNotFollowed, new FileNotFoundException(), null));

        Assert.AreEqual(isListed, listed.Count == 1);
        Assert.IsTrue(listed.TrueForAll(entry => entry.FullPath == At("s", "broken") && entry.Name == "broken" && entry.IsLink));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_FollowingTwoLinksToEachOtherOnWindows_ReportsBothOnlyWithShowErrors(bool showErrors)
    {
        LinkToEachOther();

        (int exitCode, string output, string error) = Run([.. ShowErrors(showErrors), "-L", ".", "s"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            showErrors
                ? "[fd error]: s\\x: The name of the file cannot be resolved by the system. (os error 1921)\n[fd error]: s\\y: The name of the file cannot be resolved by the system. (os error 1921)\n"
                : string.Empty,
            error);
    }

    [TestMethod]
    public void Run_FollowingTwoLinksToEachOther_AreErrorsNotResults()
    {
        LinkToEachOther();

        (_, string output, string error) = Run("-L", "--show-errors", ".", "s");

        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, Shown("[fd error]: s/x: "));
        StringAssert.Contains(error, Shown("\n[fd error]: s/y: "));
    }

    [TestMethod]
    [DataRow(true, new[] { "-L", ".", "s" }, "s/a/\n", "s/a/up", "s")]
    [DataRow(false, new[] { "-L", ".", "s" }, "s/a/\n", "", "")]
    [DataRow(true, new[] { "-L" }, "s/\ns/a/\n", "./s/a/up", "./s")]
    [DataRow(true, new[] { "-L", "zzz", ".", "s" }, "", "./s/a/up", "./s")]
    public void Run_FollowingALinkToADirectoryItIsIn_ReportsALoopOnlyWithShowErrors(
        bool showErrors, string[] arguments, string expectedOutput, string link, string ancestor)
    {
        Directory.CreateDirectory(At("s", "a"));
        Directory.CreateSymbolicLink(At("s", "a", "up"), "..");

        (int exitCode, string output, string error) = Run([.. ShowErrors(showErrors), .. arguments]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Shown(expectedOutput), output);
        string firstLine = error.Split('\n')[0];
        Assert.AreEqual(showErrors ? $"[fd error]: File system loop found: {ShownBelowRoot(link)} points to an ancestor {ShownBelowRoot(ancestor)}" : string.Empty, firstLine);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_UnlistableDirectoryOnWindows_IsAResultAndWithShowErrorsAnError(bool showErrors)
    {
        Directory.CreateDirectory(At("s", "locked"));

        (int exitCode, string output, string error) = Run([.. ShowErrors(showErrors), ".", "s"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("s\\locked\\\n", output);
        Assert.AreEqual(showErrors ? "[fd error]: s\\locked: Access is denied. (os error 5)\n" : string.Empty, error);
    }

    [TestMethod]
    public void Run_UnlistableDirectory_IsNamedAsBelowTheCurrentDirectoryWhenNoPathIsGiven()
    {
        Directory.CreateDirectory(At("locked"));

        (_, string output, string error) = Run("--show-errors", "locked");

        Assert.AreEqual($"locked{Separator}\n", output);
        StringAssert.StartsWith(error, "[fd error]: ./locked: ");
    }

    [TestMethod]
    public void Run_IgnoreFileWithAnInvalidGlob_IsNotReportedEvenWithShowErrors()
    {
        File.WriteAllText(At("s", ".ignore"), "[z\n");

        (int exitCode, _, string error) = Run("--show-errors", ".", "s");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("l", "s/broken\n")]
    [DataRow("f", "s/dir/file\ns/empty\ns/link/file\ns/toempty\n")]
    [DataRow("d", "s/dir/\ns/link/\n")]
    [DataRow("e", "s/empty\ns/toempty\n")]
    public void Run_FollowingWithAType_JudgesALinkByItsTarget(string type, string expected)
    {
        CreateLinksToAFileAndADirectory();

        Assert.AreEqual(Shown(expected), Run("-L", "-t", type, ".", "s").Output);
    }

    [TestMethod]
    public void Run_FollowingWithATime_ReadsTheTargetsTime()
    {
        CreateLinksToAFileAndADirectory();
        File.SetLastWriteTimeUtc(At("s", "empty"), Now.UtcDateTime.AddYears(-3));

        (_, string output, _) = Run("-L", "--changed-before", "2022-01-01", ".", "s");

        Assert.AreEqual(Shown("s/empty\ns/toempty\n"), output);
    }

    [TestMethod]
    public void Run_NotFollowing_ListsLinksAsLinks()
    {
        CreateLinksToAFileAndADirectory();

        Assert.AreEqual(Shown("s/broken\ns/link\ns/toempty\n"), Run("-L", "--no-follow", "-t", "l", ".", "s").Output);
    }

    [TestMethod]
    [DataRow(true, "s/mounted/\n")]
    [DataRow(false, "s/mounted/\ns/mounted/inside\n")]
    public void Run_DirectoryOnAnotherFileSystem_IsListedButNotEnteredWithOneFileSystem(bool oneFileSystem, string expected)
    {
        Directory.CreateDirectory(At("s", "mounted"));
        File.WriteAllText(At("s", "mounted", "inside"), "x");

        Assert.AreEqual(Shown(expected), Run([.. oneFileSystem ? new[] { "--one-file-system" } : [], ".", "s"]).Output);
    }

    [TestMethod]
    public void Run_CurrentDirectoryGivenAsTheSearchPath_KeepsTheDotPrefix()
    {
        Assert.AreEqual($"./s{Separator}\n", Run(".", ".").Output);
        Assert.AreEqual($"./s{Separator}\n", Run(".", "./.").Output);
        Assert.AreEqual($"s{Separator}\n", Run(".").Output);
    }

    [TestMethod]
    public void Run_SearchPathBelowTheCurrentDirectory_IsShownAsGiven()
    {
        Directory.CreateDirectory(At("s", "a"));

        Assert.AreEqual($"./s{Separator}a{Separator}\n", Run(".", "./s").Output);
    }

    [TestMethod]
    public void FinalTarget_PathThatIsNoLinkOrIsMissing_IsThePathItself()
    {
        Assert.AreEqual(At("s"), FdResultVisitor.FinalTarget(At("s")));
        Assert.AreEqual(At("missing"), FdResultVisitor.FinalTarget(At("missing")));
    }

    [TestMethod]
    public void AiHelp_DescribesTheThreeOptions()
    {
        string help = new FdCommand().AiHelp;

        StringAssert.Contains(help, "`-L`, `--follow` (alias `--dereference`)");
        StringAssert.Contains(help, "`--show-errors`");
        StringAssert.Contains(help, "`--one-file-system` (aliases `--mount`, `--xdev`)");
    }

    private void LinkToEachOther()
    {
        File.CreateSymbolicLink(At("s", "x"), "y");
        File.CreateSymbolicLink(At("s", "y"), "x");
    }

    private void CreateLinksToAFileAndADirectory()
    {
        Directory.CreateDirectory(At("s", "dir"));
        File.WriteAllText(At("s", "dir", "file"), "x");
        File.WriteAllText(At("s", "empty"), string.Empty);
        File.CreateSymbolicLink(At("s", "broken"), "nowhere");
        Directory.CreateSymbolicLink(At("s", "link"), "dir");
        File.CreateSymbolicLink(At("s", "toempty"), "empty");
    }

    private static string[] ShowErrors(bool showErrors) => showErrors ? ["--show-errors"] : [];

    private static string Shown(string text) => text.Replace('/', Separator);

    // The walk joins names onto "./" with the platform's separator, as fd does.
    private static string ShownBelowRoot(string path) => path.StartsWith("./", StringComparison.Ordinal) ? "./" + Shown(path[2..]) : Shown(path);

    private string At(params string[] names) => Path.Join([root, .. names]);

    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new PartlyRefusingFileSystem(), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, new FixedClock(Now));
        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}
