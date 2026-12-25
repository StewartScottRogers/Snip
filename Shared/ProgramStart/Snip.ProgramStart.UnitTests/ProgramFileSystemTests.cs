namespace Snip.ProgramStart;

[TestClass]
public sealed class ProgramFileSystemTests
{
    private static readonly ProgramFileSystem Windows = ProgramFiles.OnWindows([]);
    private static readonly ProgramFileSystem Unix = ProgramFiles.OnUnix(null);

    [TestMethod]
    [DataRow(@"C:\a", true)]
    [DataRow("C:/a", true)]
    [DataRow(@"\\server\share", true)]
    [DataRow(@"C:a", false)]
    [DataRow(@"\a\b", false)]
    [DataRow(@"a\b", false)]
    [DataRow("C:", false)]
    public void IsFullPath_OnWindows_NeedsADriveAndASeparatorOrAServer(string path, bool expected) => Assert.AreEqual(expected, Windows.IsFullPath(path));

    [TestMethod]
    [DataRow("/a", true)]
    [DataRow("a/b", false)]
    [DataRow("", false)]
    public void IsFullPath_Elsewhere_StartsAtTheRoot(string path, bool expected) => Assert.AreEqual(expected, Unix.IsFullPath(path));

    [TestMethod]
    [DataRow("tool.exe", @"C:\here\tool.exe")]
    [DataRow(@".\tool", @"C:\here\.\tool")]
    [DataRow(@"C:\b\tool", @"C:\b\tool")]
    [DataRow("C:tool", "C:tool")]
    [DataRow(@"\tool", @"\tool")]
    [DataRow("/tool", "/tool")]
    public void FullPath_OnWindows_StartsAtTheCurrentDirectory(string path, string expected) => Assert.AreEqual(expected, Windows.FullPath(path));

    [TestMethod]
    [DataRow("sub/tool", "/here/sub/tool")]
    [DataRow("/b/tool", "/b/tool")]
    [DataRow("a:b", "/here/a:b")]
    public void FullPath_Elsewhere_StartsAtTheCurrentDirectory(string path, string expected) => Assert.AreEqual(expected, Unix.FullPath(path));

    [TestMethod]
    public void Join_EmptyDirectory_IsTheCurrentOne()
    {
        Assert.AreEqual("./tool", Unix.Join(string.Empty, "tool"));
        Assert.AreEqual(@".\tool", Windows.Join(string.Empty, "tool"));
        Assert.AreEqual("/a/tool", Unix.Join("/a/", "tool"));
    }

    [TestMethod]
    public void CommandInterpreter_IsWindowsOwn() => Assert.AreEqual(@"C:\Windows\System32\cmd.exe", Windows.CommandInterpreter);

    [TestMethod]
    [DataRow(":.:sub:/bad:/usr/bin", "/usr/bin/stty")]
    [DataRow(null, "/usr/bin/stty")]
    [DataRow(".", null)]
    public void FindInFullPathDirectories_PassesOverTheCurrentDirectory(string? searchPath, string? expected)
    {
        ProgramFileSystem files = ProgramFiles.OnUnix(searchPath, "./stty", "sub/stty", "text /bad/stty", "/usr/bin/stty", "/here/stty");

        Assert.AreEqual(expected, files.FindInFullPathDirectories("stty"));
    }

    [TestMethod]
    public void OfThisProcess_LooksAtTheDisk()
    {
        ProgramFileSystem files = ProgramFileSystem.OfThisProcess;

        Assert.AreEqual(OperatingSystem.IsWindows(), files.IsWindows);
        Assert.AreEqual(ProgramFileKind.Directory, files.Look(files.CurrentDirectory()));
        Assert.AreEqual(ProgramFileKind.Missing, files.Look(files.Join(files.CurrentDirectory(), "no-such-file")));
        Assert.AreEqual(ProgramFileKind.Executable, files.Look(Environment.ProcessPath!));
    }
}
