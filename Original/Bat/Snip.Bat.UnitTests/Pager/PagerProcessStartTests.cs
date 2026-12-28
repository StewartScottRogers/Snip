using System.Diagnostics;
using Snip.ProgramStart;

namespace Snip.Bat.Pager;

[TestClass]
public sealed class PagerProcessStartTests
{
    [TestMethod]
    [DataRow("./less", "/here/./less")]
    [DataRow("/usr/bin/less", "/usr/bin/less")]
    [DataRow("/usr/bin/less.bat", "/usr/bin/less.bat")]
    public void For_OnUnix_GivesAFullPath(string programPath, string expected)
    {
        ProcessStartInfo start = PagerProcessStart.For(programPath, ["-R"], Files(isWindows: false, "/here"))!.WithProcess!;

        Assert.AreEqual(expected, start.FileName);
        CollectionAssert.AreEqual(new[] { "-R" }, start.ArgumentList);
    }

    [TestMethod]
    [DataRow(@"C:\b\less.exe", @"C:\b\less.exe")]
    [DataRow(@"C:\b\my.less", @"C:\b\my.less.exe")]
    [DataRow(@".\less.com", @"C:\here\.\less.com")]
    public void For_OnWindows_StartsTheExeBesideAFileWithoutThatEndingUnderTheNameFound(string programPath, string expected)
    {
        WindowsSpawnRequest request = PagerProcessStart.For(programPath, ["-R"], Files(isWindows: true, @"C:\here"))!.WithWindowsSpawn!;

        Assert.AreEqual(expected, request.Path);
        Assert.AreEqual($"\"{programPath}\" -R", request.CommandLine);
    }

    [TestMethod]
    public void For_BatchFile_QuotesWhatCmdWouldRun()
    {
        WindowsSpawnRequest request = PagerProcessStart.For(@"C:\b\less.cmd", ["a&b"], Files(isWindows: true, @"C:\here"))!.WithWindowsSpawn!;

        Assert.AreEqual(@"C:\Windows\System32\cmd.exe", request.Path);
        Assert.AreEqual(@"cmd.exe /e:ON /v:OFF /d /c """"C:\b\less.cmd"" ""a&b""""", request.CommandLine);
    }

    [TestMethod]
    [DataRow("/usr/bin/less", "a\0b")]
    [DataRow("/usr/bin/le\0ss", "a")]
    public void For_NulInThePathOrAnArgument_IsNothing(string programPath, string argument) =>
        Assert.IsNull(PagerProcessStart.For(programPath, ["-R", argument], Files(isWindows: false, "/here")));

    [TestMethod]
    public void For_BatchFileWithALineBreakInAnArgument_IsNothing() =>
        Assert.IsNull(PagerProcessStart.For(@"C:\b\less.cmd", ["a\nb"], Files(isWindows: true, @"C:\here")));

    [TestMethod]
    public void For_QuoteInTheNameOnWindows_IsNothing() =>
        Assert.IsNull(PagerProcessStart.For("C:\\b\\le\"ss.exe", [], Files(isWindows: true, @"C:\here")));

    private static ProgramFileSystem Files(bool isWindows, string currentDirectory) => new(
        isWindows, _ => null, () => currentDirectory, string.Empty, @"C:\Windows", path => path == @"C:\b\my.less.exe" ? ProgramFileKind.Executable : ProgramFileKind.Missing);
}
