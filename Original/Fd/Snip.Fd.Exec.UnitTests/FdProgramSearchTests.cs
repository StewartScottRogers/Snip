using System.ComponentModel;

namespace Snip.Fd.Exec;

/// <summary>The answers are fd 10.5.2's on Linux and Windows, measured with a marker program in each place.</summary>
[TestClass]
public sealed class FdProgramSearchTests
{
    [TestMethod]
    [DataRow("tool", @"C:\a", null)]
    [DataRow("tool", @"C:\a;C:\b", @"C:\b\tool.exe")]
    [DataRow("tool", ";;", null)]
    [DataRow("tool", null, null)]
    [DataRow("tool", ".", @".\tool.exe")]
    [DataRow("tool", @"""C:\b""", @"C:\b\tool.exe")]
    [DataRow("beside", @"C:\b", @"C:\app\beside.exe")]
    [DataRow("own", @"C:\b", @"C:\Windows\System32\own.exe")]
    [DataRow("notepad", @"C:\b", @"C:\Windows\notepad.exe")]
    [DataRow("my.tool", @"C:\b", null)]
    [DataRow("run", @"C:\b", null)]
    [DataRow("run.bat", @"C:\b", @"C:\b\run.bat")]
    [DataRow(@".\tool", @"C:\b", @".\tool.exe")]
    [DataRow(@"./plain", @"C:\b", "./plain")]
    [DataRow(@".\tool.exe", @"C:\b", @".\tool.exe")]
    [DataRow(@"sub\tool", @"C:\b", null)]
    public void Find_OnWindows_NeverLooksInTheCurrentDirectoryByItself(string program, string? searchPath, string? expected)
    {
        FdProgramSearch search = new(ProgramFiles.OnWindows(
            searchPath,
            @"C:\here\tool.exe", @".\tool.exe", "./plain", @"C:\b\tool.exe", @"C:\b\sub\tool.exe", @"C:\b\own.exe", @"C:\b\beside.exe", @"C:\b\my.tool.exe", @"C:\b\run.bat",
            @"C:\app\beside.exe", @"C:\Windows\System32\own.exe", @"C:\Windows\notepad.exe"));

        FdProgramLookup lookup = search.Find(program);

        Assert.AreEqual(new FdProgramLookup(expected, expected is null ? FdCommandOutcome.ProgramNotFound() : null), lookup);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(@"sub\")]
    [DataRow("sub/")]
    public void Find_NoFileNameOnWindows_SaysSoAsRustDoes(string program) =>
        Assert.AreEqual(FdCommandOutcome.LaunchFailed("program path has no file name"), new FdProgramSearch(ProgramFiles.OnWindows(@"C:\b")).Find(program).Failure);

    [TestMethod]
    [DataRow("tool", "/a", null)]
    [DataRow("tool", "/a:/b", "/b/tool")]
    [DataRow("tool", "/text:/b", "/b/tool")]
    [DataRow("tool", "/a:", "tool")]
    [DataRow("tool", "", "tool")]
    [DataRow("tool", null, "/usr/bin/tool")]
    [DataRow("beside", "/a", null)]
    [DataRow("./tool", "/b", "./tool")]
    [DataRow("sub/tool", "/b", null)]
    [DataRow("", "/b", null)]
    public void Find_Elsewhere_SearchesPathAsTheCLibraryDoes(string program, string? searchPath, string? expected)
    {
        FdProgramSearch search = new(ProgramFiles.OnUnix(searchPath, "/here/tool", "tool", "./tool", "/text/tool", "/b/tool", "/b/sub/tool", "/app/beside", "/usr/bin/tool"));

        FdProgramLookup lookup = search.Find(program);

        Assert.AreEqual(new FdProgramLookup(expected, expected is null ? FdCommandOutcome.ProgramNotFound() : null), lookup);
    }

    [TestMethod]
    [DataRow("tool")]
    [DataRow("/text/tool")]
    public void Find_OnlyAFileNobodyMayExecute_SaysPermissionDenied(string program)
    {
        FdProgramLookup lookup = new FdProgramSearch(ProgramFiles.OnUnix("/a:/text", "/text/tool")).Find(program);

        Assert.AreEqual(new FdProgramLookup(null, FdCommandOutcome.LaunchFailed($"{new Win32Exception(13).Message} (os error 13)")), lookup);
    }
}
