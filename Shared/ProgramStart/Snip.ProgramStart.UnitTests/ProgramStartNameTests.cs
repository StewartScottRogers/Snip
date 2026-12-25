namespace Snip.ProgramStart;

[TestClass]
public sealed class ProgramStartNameTests
{
    [TestMethod]
    [DataRow("/a:/b", null, "tool")]
    [DataRow("/a:/b", "/here/tool", "/b/tool")]
    [DataRow("/a:/b", "text /here/tool", "/b/tool")]
    [DataRow("/a:/b", "/app/tool", "/b/tool")]
    [DataRow("/b:", null, "/b/tool")]
    [DataRow("/b:sub", null, "/b/tool")]
    [DataRow(null, null, "/b/tool")]
    public void For_NameOnUnix_IsKeptOnlyWhenNothingElseCouldRun(string? searchPath, string? other, string expected)
    {
        ProgramFileSystem files = ProgramFiles.OnUnix(searchPath, "/b/tool", other ?? "/none");

        Assert.AreEqual(expected, ProgramStartName.For("tool", "/b/tool", files));
    }

    [TestMethod]
    [DataRow("./tool", "./tool", "./tool")]
    [DataRow("./beside", "./beside", "/here/./beside")]
    [DataRow("./gone", "./gone", "/here/./gone")]
    [DataRow("/b/tool", "/b/tool", "/b/tool")]
    [DataRow("tool", "./tool", "/here/./tool")]
    [DataRow(" x", "/b/ x", "/b/ x")]
    public void For_PathOnUnix_IsFullWhenDotNetWouldLookElsewhere(string program, string found, string expected)
    {
        ProgramFileSystem files = ProgramFiles.OnUnix("/b", "/here/./tool", "/here/./beside", "/app/./beside", "/b/tool", "/b/ x");

        Assert.AreEqual(expected, ProgramStartName.For(program, found, files));
    }

    [TestMethod]
    [DataRow("tool", @"C:\b\tool.exe", @"C:\b", null, "tool")]
    [DataRow("TOOL.exe", @"C:\b\tool.exe", @"C:\b", null, "TOOL.exe")]
    [DataRow("tool", @"C:\b\tool.exe", @"C:\b", @"C:\here\tool.exe", @"C:\b\tool.exe")]
    [DataRow("tool", @"C:\b\tool.exe", @"C:\b", @"C:\Windows\System32\tool.exe", @"C:\b\tool.exe")]
    [DataRow("tool", @"C:\b\tool.exe", @"C:\b", @"C:\Windows\System\tool.exe", @"C:\b\tool.exe")]
    [DataRow("tool", @"C:\b\tool.exe", @"C:\b", @"C:\Windows\tool.exe", @"C:\b\tool.exe")]
    [DataRow("tool", @"C:\b\tool.exe", @"""C:\b""", null, @"C:\b\tool.exe")]
    [DataRow("tool", @"C:\b\tool.bat", @"C:\b", null, @"C:\b\tool.bat")]
    [DataRow("own", @"C:\Windows\System32\own.exe", @"C:\b", null, "own")]
    [DataRow(@".\tool", @".\tool.exe", @"C:\b", null, @".\tool")]
    [DataRow(@".\my.tool", @".\my.tool.exe", @"C:\b", null, @"C:\here\.\my.tool.exe")]
    [DataRow(@"C:\b\tool", @"C:\b\tool.exe", @"C:\b", null, @"C:\b\tool")]
    public void For_OnWindows_IsTheNameOnlyWhenCreateProcessFindsTheSameFile(string program, string found, string searchPath, string? other, string expected)
    {
        ProgramFileSystem files = ProgramFiles.OnWindows(
            new() { ["PATH"] = searchPath },
            @"C:\b\tool.exe", @"C:\b\tool.bat", @"C:\Windows\System32\own.exe", @"C:\here\.\tool.exe", @"C:\here\.\my.tool.exe", other ?? "none");

        Assert.AreEqual(expected, ProgramStartName.For(program, found, files));
    }
}
