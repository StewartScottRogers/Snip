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
    public void For_ProgramGivenByAPathOnUnix_StartsItAsGivenInTheDirectory(string program, string looked)
    {
        UnixSpawnRequest request = FdProcessStart.For([program], ProgramFiles.OnUnix("/b", looked), "/base").Start!.WithUnixSpawn!;

        Assert.AreEqual(program, request.Path);
        Assert.AreEqual(program, request.Arguments[0]);
        Assert.AreEqual("/base", request.WorkingDirectory);
    }

    [TestMethod]
    public void For_NameFoundInPath_KeepsTheNameTheProgramSees()
    {
        UnixSpawnRequest request = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool"), "/base").Start!.WithUnixSpawn!;

        Assert.AreEqual("/b/tool", request.Path);
        Assert.AreEqual("tool", request.Arguments[0]);
        Assert.AreEqual("/base", request.WorkingDirectory);
    }

    [TestMethod]
    [DataRow("rel", "/base/rel/tool", "rel/tool")]
    [DataRow(":/b", "/base/tool", "tool")]
    public void For_NameFoundThroughARelativePathEntry_StartsThePathTheSearchBuilt(string searchPath, string looked, string started)
    {
        UnixSpawnRequest request = FdProcessStart.For(["tool"], ProgramFiles.OnUnix(searchPath, looked), "/base").Start!.WithUnixSpawn!;

        Assert.AreEqual(started, request.Path);
        Assert.AreEqual("tool", request.Arguments[0]);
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
        UnixSpawnRequest request = FdProcessStart.For(["tool"], ProgramFiles.OnUnix("/b", "/b/tool")).Start!.WithUnixSpawn!;

        Assert.IsNull(request.WorkingDirectory);
    }
}
