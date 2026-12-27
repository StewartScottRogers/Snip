using Snip.ProgramStart;

namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdListCommandTests
{
    [TestMethod]
    [DataRow(false, true, "ls -l -h -d --color=always a")]
    [DataRow(false, false, "ls -l -h -d --color=never a")]
    [DataRow(true, true, "ls -l -h -d -G a")]
    [DataRow(true, false, "ls -l -h -d a")]
    public async Task For_BuildsFdsCommandForThePlatform(bool isMacOs, bool isColoured, string expected)
    {
        FdListCommand list = FdListCommand.For(Unix("/bin", "/bin/ls"), isMacOs, isColoured);

        Assert.IsTrue(list.IsFound);
        Assert.AreEqual(expected, await RunAsync(list));
    }

    [TestMethod]
    [DataRow(true, "gls -l -h -d --color=always a")]
    [DataRow(false, "gls -l -h -d --color=never a")]
    public async Task For_OnMacOsWithGls_ListsWithGls(bool isColoured, string expected)
    {
        FdListCommand list = FdListCommand.For(Unix("/bin:/opt/bin", "/bin/ls", "/opt/bin/gls"), isMacOs: true, isColoured);

        Assert.AreEqual(expected, await RunAsync(list));
    }

    [TestMethod]
    [DataRow(":/bin")]
    [DataRow(".:/bin")]
    [DataRow("planted:/bin")]
    public async Task For_WithADirectoryOfPathThatDependsOnTheCurrentOne_StartsTheFullPathAndNeverTheLsThere(string searchPath)
    {
        FdListCommand list = FdListCommand.For(Unix(searchPath, "./ls", "planted/ls", "/bin/ls"), isMacOs: false, isColoured: false);

        Assert.AreEqual("/bin/ls -l -h -d --color=never a", await RunAsync(list));
    }

    [TestMethod]
    public async Task For_WithOnlyAPlantedLs_FindsNoneAndStartsNothing()
    {
        FdListCommand list = FdListCommand.For(Unix(".::planted", "./ls", "planted/ls"), isMacOs: false, isColoured: false);
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));

        FdCommandOutcome outcome = await list.Through(launcher).LaunchAsync(["ls"], CancellationToken.None);

        Assert.IsFalse(list.IsFound);
        Assert.AreEqual(FdCommandOutcomeKind.ProgramNotFound, outcome.Kind);
        Assert.IsEmpty(launcher.Launched);
    }

    [TestMethod]
    public async Task For_OnUnixWithoutPath_StartsLsByItsName()
    {
        FdListCommand list = FdListCommand.For(Unix(null, "/bin/ls"), isMacOs: false, isColoured: false);

        Assert.AreEqual("ls -l -h -d --color=never a", await RunAsync(list));
    }

    [TestMethod]
    public async Task For_OnWindowsWithAnEmptyEntryOfPath_StartsLsByItsName()
    {
        FdListCommand list = FdListCommand.For(Windows(@"C:\tools;", @"C:\tools\ls.exe"), isMacOs: false, isColoured: false);

        Assert.AreEqual("ls -l -h -d --color=never a", await RunAsync(list));
    }

    [TestMethod]
    public async Task For_OnWindowsWithARelativeEntryOfPath_StartsTheFullPath()
    {
        FdListCommand list = FdListCommand.For(Windows(@".;C:\tools", @".\ls.exe", @"C:\tools\ls.exe"), isMacOs: false, isColoured: false);

        Assert.AreEqual(@"C:\tools\ls.exe -l -h -d --color=never a", await RunAsync(list));
    }

    private static async Task<string> RunAsync(FdListCommand list)
    {
        RecordingCommandLauncher launcher = new(_ => FdCommandOutcome.Exited(0));
        IReadOnlyList<string> commandLine = list.Template.ExpandForBatch(["a"], new FdPlaceholderExpander(FdPathSyntax.Unix, null));
        _ = await list.Through(launcher).LaunchAsync(commandLine, CancellationToken.None);
        return launcher.Launched.Single();
    }

    private static ProgramFileSystem Unix(string? searchPath, params string[] programs) => Files(false, searchPath, programs);

    private static ProgramFileSystem Windows(string? searchPath, params string[] programs) => Files(true, searchPath, programs);

    private static ProgramFileSystem Files(bool isWindows, string? searchPath, string[] programs) => new(
        isWindows,
        _ => searchPath,
        () => isWindows ? @"C:\work" : "/work",
        isWindows ? @"C:\snip" : "/snip",
        @"C:\Windows",
        path => programs.Contains(path) ? ProgramFileKind.Executable : ProgramFileKind.Missing);
}
