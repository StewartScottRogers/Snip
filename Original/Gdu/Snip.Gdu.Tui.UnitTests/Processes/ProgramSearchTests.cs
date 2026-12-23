namespace Snip.Gdu.Tui.Processes;

[TestClass]
public sealed class ProgramSearchTests
{
    private readonly Dictionary<string, string> variables = [];

    [TestMethod]
    [DataRow("sh", "/usr/bin/sh")]
    [DataRow("nosuch", null)]
    [DataRow("./tool", "./tool")]
    [DataRow("/opt/gone", "/opt/gone")]
    public void Find_OnUnix_SearchesAbsoluteDirectoriesOfPath(string program, string? expected)
    {
        variables["PATH"] = ".:/bin/:/usr/bin";

        Assert.AreEqual(expected, Search(isWindows: false, "./sh", "/usr/bin/sh", "./tool").Find(program));
    }

    [TestMethod]
    [DataRow("cmd", @"C:\Windows\cmd.exe")]
    [DataRow("run.bat", @"D:\tools\run.bat")]
    [DataRow("run", @"D:\tools\run.bat")]
    [DataRow("nosuch", null)]
    [DataRow(@"D:\tools\run", @"D:\tools\run.bat")]
    [DataRow("D:/tools/run", "D:/tools/run")]
    [DataRow("D:gone", "D:gone")]
    public void Find_OnWindows_TriesTheUsualExtensions(string program, string? expected)
    {
        variables["PATH"] = @"bin;tools\bin;D:rel;\root;C:\Windows\;D:\tools";

        Assert.AreEqual(expected, Search(isWindows: true, @"bin\cmd.exe", @"tools\bin\cmd.exe", @"D:rel\cmd.exe", @"\root\cmd.exe", @"C:\Windows\cmd.exe", @"D:\tools\run.bat").Find(program));
    }

    [TestMethod]
    public void Find_PathExtSet_TriesItsExtensionsOnly()
    {
        variables["PATH"] = @"C:\w";
        variables["PATHEXT"] = ".PS1;";

        Assert.AreEqual(@"C:\w\a.ps1", Search(isWindows: true, @"C:\w\a.exe", @"C:\w\a.ps1").Find("a"));
    }

    [TestMethod]
    public void Find_WithoutPath_FindsNoName() => Assert.IsNull(Search(isWindows: false, "/bin/sh").Find("sh"));

    [TestMethod]
    [DataRow(true, "exec: \"x\": executable file not found in %PATH%")]
    [DataRow(false, "exec: \"x\": executable file not found in $PATH")]
    public void NotFoundText_IsGos(bool isWindows, string expected) => Assert.AreEqual(expected, Search(isWindows).NotFoundText("x"));

    private ProgramSearch Search(bool isWindows, params string[] programs) => new(isWindows, variables.GetValueOrDefault, programs.Contains);
}
