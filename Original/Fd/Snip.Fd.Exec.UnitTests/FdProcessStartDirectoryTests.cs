using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>A command started in a base directory: a program given by a relative path is that directory's (measured on fd 10.5.2).</summary>
[TestClass]
public sealed class FdProcessStartDirectoryTests
{
    [TestMethod]
    [DataRow("./tool", "/base/./tool")]
    [DataRow("sub/tool", "/base/sub/tool")]
    [DataRow("/b/tool", "/b/tool")]
    public void For_ProgramGivenByAPath_IsStartedByItsFullPathInTheDirectory(string program, string started)
    {
        ProcessStartInfo start = FdProcessStart.For([program], ProgramFiles.OnUnix("/b", started), "/base").Start!.WithProcess!;

        Assert.AreEqual(started, start.FileName);
        Assert.AreEqual("/base", start.WorkingDirectory);
    }

    [TestMethod]
    public void For_NameFoundInPath_KeepsTheNameTheProgramSees()
    {
        ProcessStartInfo start = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool"), "/base").Start!.WithProcess!;

        Assert.AreEqual("tool", start.FileName);
        Assert.AreEqual("/base", start.WorkingDirectory);
    }

    [TestMethod]
    public void For_NameFoundThroughARelativePathEntry_IsTheDirectorys()
    {
        ProcessStartInfo start = FdProcessStart.For(["tool"], ProgramFiles.OnUnix(".", "/base/./tool"), "/base").Start!.WithProcess!;

        Assert.AreEqual("/base/./tool", start.FileName);
    }

    [TestMethod]
    [DataRow(@".\tool.exe", @"C:\base\.\tool.exe")]
    [DataRow(@"\dir\tool.exe", @"C:\dir\tool.exe")]
    public void For_RelativePathOnWindows_IsStartedByItsFullPathAndSeesThePathAsGiven(string program, string started)
    {
        WindowsSpawnRequest request = FdProcessStart.For([program], ProgramFiles.OnWindows(@"C:\b", started), @"C:\base").Start!.WithWindowsSpawn!;

        Assert.AreEqual(started, request.Path);
        Assert.AreEqual($"\"{program}\"", request.CommandLine);
        Assert.AreEqual(@"C:\base", request.WorkingDirectory);
    }

    [TestMethod]
    public void For_NoDirectory_LeavesTheProcesssOwn()
    {
        ProcessStartInfo start = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool")).Start!.WithProcess!;

        Assert.AreEqual(string.Empty, start.WorkingDirectory);
    }
}
