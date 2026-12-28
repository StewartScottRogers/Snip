using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>What is handed to <c>/bin/sh</c> for names that are not UTF-8; FdNameBytesExecDifferentialTests run it on Linux (ADR-0469).</summary>
[TestClass]
public sealed class ByteKeepingCommandLineTests
{
    // PathBytes holds the byte FF, which is not UTF-8, as this.
    private const string ByteFf = "\uDCFF";

    [TestMethod]
    public void For_ArgumentNotUtf8_OnUnix_StartsTheShellWithItsBytesSpelled()
    {
        ProcessStartInfo? start = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnUnix("/b", "/b/tool")).Start?.WithProcess;

        Assert.AreEqual("/bin/sh", start!.FileName);
        CollectionAssert.AreEqual(new[] { "xtool", "bbad\\0377" }, start.ArgumentList.Skip(3).ToArray());
        Assert.IsTrue(start.RedirectStandardOutput && start.RedirectStandardError && !start.RedirectStandardInput);
    }

    [TestMethod]
    public void For_ProgramNotUtf8_OnUnix_StartsTheShellWithItsPathSpelled()
    {
        string program = "/b/tool" + ByteFf;

        ProcessStartInfo? start = FdProcessStart.For([program], ProgramFiles.OnUnix(null, program)).Start?.WithProcess;

        Assert.AreEqual("/bin/sh", start!.FileName);
        CollectionAssert.AreEqual(new[] { "b/b/tool\\0377" }, start.ArgumentList.Skip(3).ToArray());
    }

    [TestMethod]
    public void For_HalfASurrogatePair_OnWindows_StartsTheProgramItself()
    {
        (PreparedStart? start, _) = FdProcessStart.For(["tool", "bad" + ByteFf], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.exe"));

        Assert.AreEqual(@"C:\b\tool.exe", start!.WithWindowsSpawn!.Path);
        Assert.AreEqual("\"tool\" bad" + ByteFf, start.WithWindowsSpawn.CommandLine);
    }

    [TestMethod]
    public void CostOf_ByteNotUtf8_CountsOneByte() =>
        Assert.AreEqual(1 + BatchCommandLineLimit.ArgumentOverhead, BatchCommandLineLimit.CostOf([ByteFf]));
}
