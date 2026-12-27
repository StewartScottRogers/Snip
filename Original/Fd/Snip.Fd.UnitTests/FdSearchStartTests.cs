using Snip.Command.Abstractions;
using Snip.Walk;

namespace Snip.Fd;

/// <summary><c>-C</c>, <c>--search-path</c> and <c>--relative-path</c> over a real temporary tree (measured on fd 10.5.2).</summary>
[TestClass]
public sealed class FdSearchStartTests
{
    private string root = "";

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-start-").FullName;
        Directory.CreateDirectory(Path.Join(root, "base", "sub"));
        Directory.CreateDirectory(Path.Join(root, "other"));
        File.WriteAllText(Path.Join(root, "base", "a.txt"), "");
        File.WriteAllText(Path.Join(root, "base", "sub", "b.log"), "");
        File.WriteAllText(Path.Join(root, "base", "ignored"), "sub\n");
        File.WriteAllText(Path.Join(root, "other", "e.txt"), "");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    private (int ExitCode, string Output, string Error) Find(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdCommand command = new(new FdSearch(FdPathFiles.WalkedDisk, FdPathFiles.IgnoreFiles, NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System), () => root);
        int exitCode = command.Run(new SnipInvocation(["--path-separator", "/", .. arguments], TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    public void Find_BaseDirectory_ListsItsEntriesRelativeToIt()
    {
        (int exitCode, string output, string error) = Find("-C", "base", "txt|log");

        Assert.AreEqual("", error);
        Assert.AreEqual("a.txt\nsub/b.log\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Find_BaseDirectory_ReadsSearchPathsAndIgnoreFilesFromIt()
    {
        (_, string output, string error) = Find("--base-directory", "base", "--ignore-file", "ignored", "txt|log", ".", "../other");

        Assert.AreEqual("", error);
        Assert.AreEqual("./a.txt\n../other/e.txt\n", output);
    }

    [TestMethod]
    public void Find_BaseDirectoryWithAbsolutePath_PrintsPathsBelowIt()
    {
        (_, string output, _) = Find("-C", "base", "-a", "a[.]txt");

        StringAssert.EndsWith(output, "/base/a.txt\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("missing")]
    [DataRow("base/a.txt")]
    public void Find_BaseDirectoryThatIsNone_StopsBeforeTheSearchPathsAreRead(string given)
    {
        (int exitCode, string output, string error) = Find("-C", given, "(", "nowhere");

        Assert.AreEqual($"[fd error]: The '--base-directory' path \"{given}\" is not a directory.\n", error);
        Assert.AreEqual("", output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Find_SearchPath_ListsEachAsAPositionalOne()
    {
        (_, string output, string error) = Find("--search-path", "other", "--search-path", "missing", "-C", ".");

        Assert.AreEqual("[fd error]: Search path \"missing\" is not a directory.\n", error);
        Assert.AreEqual("other/e.txt\n", output);
    }

    [TestMethod]
    public void Find_RelativePathAfterAbsolutePath_PrintsRelativePaths()
    {
        (_, string output, _) = Find("-a", "--relative-path", "e[.]txt", "other");

        Assert.AreEqual("other/e.txt\n", output);
    }

    [TestMethod]
    public void Find_ExecUnderABaseDirectory_GivesTheLauncherThatDirectory()
    {
        List<string?> directories = [];
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            FdPathFiles.WalkedDisk, FdPathFiles.IgnoreFiles, NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System, _ => null, () => false,
            (standardOutput, standardError, whole, directory) =>
            {
                directories.Add(directory);
                return FdSearch.LaunchProcesses(standardOutput, standardError, whole, directory);
            });
        FdCommand command = new(search, () => root);

        // Nothing matches, so no process is started.
        command.Run(new SnipInvocation(["-C", "base", "nothing", "-x", "tool"], TextReader.Null, output, error, CancellationToken.None));
        command.Run(new SnipInvocation(["nothing", "-X", "tool"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual("", error.ToString());
        Assert.HasCount(2, directories);
        StringAssert.EndsWith(directories[0]!, "base", StringComparison.Ordinal);
        Assert.IsNull(directories[1]);
    }

    [TestMethod]
    public void Enter_DirectoryTheUserMayNotGoInto_SaysSoAsFdDoes()
    {
        string? entered = FdBaseDirectory.Enter("base", root, runsCommands: false, OperatingSystem.IsWindows(), _ => false, out string? refusal);

        Assert.IsNull(entered);
        Assert.AreEqual("[fd error]: Could not set \"base\" as the current working directory: Permission denied (os error 13)\n", refusal);
    }

    // A lone surrogate is how a byte that is not UTF-8 is held; Windows can name a folder by one too, so the rule is checked there.
    // The process's own command line is the test host's, so the arguments by their bytes are given here.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(true, 0, "")]
    [DataRow(false, 2, "error: invalid UTF-8 was detected")]
    public void Find_BytesThatAreNotUtf8_AreTakenInTheBaseDirectoryAndNotInThePattern(bool inBaseDirectory, int expected, string error)
    {
        // An attribute cannot hold a lone surrogate, which is how such a byte is held.
        string bytes = "d\uDCFF";
        string[] arguments = inBaseDirectory ? ["-C", bytes, "."] : ["-C", "base", bytes];
        Directory.CreateDirectory(Path.Join(root, bytes));
        using StringWriter errors = new();
        FdSearch search = new(FdPathFiles.WalkedDisk, FdPathFiles.IgnoreFiles, NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, TimeProvider.System);
        FdCommand command = new(search, () => root) { KeepArgumentBytes = _ => arguments };

        int exitCode = command.Run(new SnipInvocation([.. arguments], TextReader.Null, TextWriter.Null, errors, CancellationToken.None));

        Assert.AreEqual(expected, exitCode);
        StringAssert.StartsWith(errors.ToString(), error, StringComparison.Ordinal);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Enter_PathThatIsNotUtf8OffWindows_IsRefusedOnlyForCommands()
    {
        string name = "d\uDCFF";
        Directory.CreateDirectory(Path.Join(root, name));

        string? forPrinting = FdBaseDirectory.Enter(name, root, runsCommands: false, isWindows: false, _ => true, out string? printingRefusal);
        string? forCommands = FdBaseDirectory.Enter(name, root, runsCommands: true, isWindows: false, _ => true, out string? refusal);

        Assert.IsNull(printingRefusal);
        StringAssert.EndsWith(forPrinting!, name, StringComparison.Ordinal);
        Assert.IsNull(forCommands);
        Assert.AreEqual("snip find: -x and -X cannot start a command in a --base-directory whose path is not UTF-8; nothing was done.\n", refusal);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void OnDisk_PathBelowADrive_StartsFromTheWorkingDirectoryOnThatDrive()
    {
        Assert.AreEqual(@"Q:\w\sub", FdBaseDirectory.OnDisk("Q:sub", @"Q:\w"));
        Assert.AreEqual(@"Q:\w\sub", FdBaseDirectory.OnDisk("sub", @"Q:\w"));
    }
}
