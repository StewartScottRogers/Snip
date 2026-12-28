using Snip.ProgramStart;

namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdProcessStartTests
{
    [TestMethod]
    public void For_FileOfTheNameInTheCurrentDirectory_StartsTheOneInPathUnderTheNameAsGiven()
    {
        (PreparedStart? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool", "a b"], ProgramFiles.OnUnix("/b", "/here/tool", "/b/tool"));

        Assert.IsNull(failure);
        UnixSpawnRequest request = start!.WithUnixSpawn!;
        Assert.AreEqual("/b/tool", request.Path);
        CollectionAssert.AreEqual(new[] { "tool", "a b" }, request.Arguments.ToArray());
        Assert.IsTrue(request.RedirectsOutput && request.RedirectsError && !request.RedirectsInput && request.BlocksNoSignal);
    }

    [TestMethod]
    public void For_OnlyInTheCurrentDirectory_IsNotFound()
    {
        (PreparedStart? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool"], ProgramFiles.OnWindows(@"C:\b", @"C:\here\tool.exe"));

        Assert.IsNull(start);
        Assert.AreEqual(FdCommandOutcome.ProgramNotFound(), failure);
    }

    [TestMethod]
    [DataRow("tool", "tool")]
    [DataRow("tool.bat", "/b/tool.bat")]
    public void For_NameOnUnix_KeepsTheNameTheProgramSees(string program, string found)
    {
        (PreparedStart? start, _) = FdProcessStart.For([program], ProgramFiles.OnUnix("/b", "/b/tool", found));

        Assert.AreEqual(program, start!.WithUnixSpawn!.Arguments[0]);
    }

    [TestMethod]
    [DataRow("\"C:\\a b\"", @"C:\a b\tool.exe")]
    [DataRow(@"C:\b;rel", @"C:\b\tool.exe")]
    public void For_OnWindows_GivesTheFileFoundAndApartFromItTheNameAsGiven(string searchPath, string found)
    {
        (PreparedStart? start, _) = FdProcessStart.For(["tool", "a b"], ProgramFiles.OnWindows(searchPath, found));

        WindowsSpawnRequest request = start!.WithWindowsSpawn!;
        Assert.IsNull(start.WithUnixSpawn);
        Assert.AreEqual(found, request.Path);
        Assert.AreEqual("\"tool\" \"a b\"", request.CommandLine);
        Assert.IsNull(request.WorkingDirectory);
        Assert.IsTrue(request.RedirectsOutput && request.RedirectsError && !request.RedirectsInput);
    }

    [TestMethod]
    public void For_BatchFile_RunsWindowsOwnCmdWithTheFileNameQuoted()
    {
        (PreparedStart? start, _) = FdProcessStart.For(["tool.bat", "a&b.txt"], ProgramFiles.OnWindows(".", @".\tool.bat"));

        WindowsSpawnRequest request = start!.WithWindowsSpawn!;
        Assert.AreEqual(@"C:\Windows\System32\cmd.exe", request.Path);
        Assert.AreEqual(@"cmd.exe /e:ON /v:OFF /d /c """"C:\here\.\tool.bat"" ""a&b.txt""""", request.CommandLine);
        Assert.IsTrue(request.RedirectsOutput);
    }

    [TestMethod]
    public void For_BatchFileWithALineBreakInAnArgument_IsRefusedAsRustDoes()
    {
        (PreparedStart? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool.bat", "a\nb"], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.bat"));

        Assert.IsNull(start);
        Assert.AreEqual(FdCommandOutcome.LaunchFailed("batch file arguments are invalid"), failure);
    }

    [TestMethod]
    public void For_NulInAnArgument_IsRefusedAsRustDoes()
    {
        (PreparedStart? start, FdCommandOutcome? failure) = FdProcessStart.For(["tool", "a\0b"], ProgramFiles.OnWindows(@"C:\b", @"C:\b\tool.exe"));

        Assert.IsNull(start);
        Assert.AreEqual(FdCommandOutcome.LaunchFailed("nul byte found in provided data"), failure);
    }
}
