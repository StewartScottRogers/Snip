using System.Diagnostics;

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
        (ProcessStartInfo? start, _) = FdProcessStart.For([program], ProgramFiles.OnUnix("/b", started), "/base");

        Assert.AreEqual(started, start!.FileName);
        Assert.AreEqual("/base", start.WorkingDirectory);
    }

    [TestMethod]
    public void For_NameFoundInPath_KeepsTheNameTheProgramSees()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool"), "/base");

        Assert.AreEqual("tool", start!.FileName);
        Assert.AreEqual("/base", start.WorkingDirectory);
    }

    [TestMethod]
    public void For_NameFoundThroughARelativePathEntry_IsTheDirectorys()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool"], ProgramFiles.OnUnix(".", "/base/./tool"), "/base");

        Assert.AreEqual("/base/./tool", start!.FileName);
    }

    [TestMethod]
    [DataRow(@".\tool.exe", @"C:\base\.\tool.exe")]
    [DataRow(@"\dir\tool.exe", @"C:\dir\tool.exe")]
    public void For_RelativePathOnWindows_IsStartedByItsFullPath(string program, string started)
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For([program], ProgramFiles.OnWindows(@"C:\b", started), @"C:\base");

        Assert.AreEqual(started, start!.FileName);
    }

    [TestMethod]
    public void For_NoDirectory_LeavesTheProcesssOwn()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool"));

        Assert.AreEqual(string.Empty, start!.WorkingDirectory);
    }
}
