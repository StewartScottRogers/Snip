using System.Diagnostics;

namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdProcessStartTests
{
    [TestMethod]
    public void For_FileOfTheNameInTheCurrentDirectory_GivesTheFullPathOfTheOneInPath()
    {
        (ProcessStartInfo? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool", "a b"], ProgramFiles.OnUnix("/b", "/here/tool", "/b/tool"));

        Assert.IsNull(failure);
        Assert.AreEqual("/b/tool", start!.FileName);
        CollectionAssert.AreEqual(new[] { "a b" }, start.ArgumentList);
        Assert.IsTrue(start.RedirectStandardOutput && start.RedirectStandardError && !start.RedirectStandardInput);
    }

    [TestMethod]
    public void For_OnlyInTheCurrentDirectory_IsNotFound()
    {
        (ProcessStartInfo? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool"], ProgramFiles.OnWindows(@"C:\b", @"C:\here\tool.exe"));

        Assert.IsNull(start);
        Assert.AreEqual(FdCommandOutcome.ProgramNotFound(), failure);
    }

    [TestMethod]
    [DataRow("tool", "tool")]
    [DataRow("tool.bat", "/b/tool.bat")]
    public void For_NothingElseOfTheName_KeepsTheNameTheProgramSees(string program, string found)
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For([program], ProgramFiles.OnUnix("/b", "/b/tool", found));

        Assert.AreEqual(program, start!.FileName);
    }

    [TestMethod]
    public void For_BatchFile_RunsWindowsOwnCmdWithTheFileNameQuoted()
    {
        (ProcessStartInfo? start, _) = FdProcessStart.For(["tool.bat", "a&b.txt"], ProgramFiles.OnWindows(".", @".\tool.bat"));

        Assert.AreEqual(@"C:\Windows\System32\cmd.exe", start!.FileName);
        Assert.AreEqual(@"/e:ON /v:OFF /d /c """"C:\here\.\tool.bat"" ""a&b.txt""""", start.Arguments);
        Assert.IsTrue(start.RedirectStandardOutput);
    }

    [TestMethod]
    public void For_BatchFileWithALineBreakInAnArgument_IsRefusedAsRustDoes()
    {
        (ProcessStartInfo? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool.bat", "a\nb"], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.bat"));

        Assert.IsNull(start);
        Assert.AreEqual(FdCommandOutcome.LaunchFailed("batch file arguments are invalid"), failure);
    }
}
