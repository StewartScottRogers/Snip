namespace Snip.Bat.Pager;

[TestClass]
public sealed class PagerProgramSearchTests
{
    [TestMethod]
    [DataRow("less", @"C:\a;;C:\b\", @"C:\b\less.exe")]
    [DataRow("less", @"""C:\q d""", @"C:\q d\less.com")]
    [DataRow("less", @"""C:\p;q""", @"C:\p;q\less.exe")]
    [DataRow("less.exe", @"C:\a;C:\b", @"C:\b\less.exe")]
    [DataRow("less", @"C:\plain", @"C:\plain\less")]
    [DataRow("less.cmd", @"C:\b", null)]
    [DataRow("./less", @"C:\b", null)]
    [DataRow("less", null, null)]
    [DataRow(@"C:\nowhere\less.exe", @"C:\b", @"C:\nowhere\less.exe")]
    [DataRow("C:/nowhere/less.exe", @"C:\b", "C:/nowhere/less.exe")]
    [DataRow(@"\\server\share\less.exe", @"C:\b", @"\\server\share\less.exe")]
    [DataRow("C:less", @"C:\b", null)]
    [DataRow("ab", @"C:\b", null)]
    public void Find_OnWindows_SearchesThePathOnly(string program, string? searchPath, string? expected)
    {
        HashSet<string> programs = [@"C:\b\less.exe", @"C:\p;q\less.exe", @"C:\q d\less.com", @"C:\q d\less.exe", @"C:\plain\less", @"C:\plain\less.exe"];

        Assert.AreEqual(expected, PagerProgramSearch.Find(program, searchPath, true, programs.Contains));
    }

    [TestMethod]
    [DataRow("less", "/a:/b/", "/b/less")]
    [DataRow("less", null, "/usr/bin/less")]
    [DataRow("here", "/a:", "./here")]
    [DataRow("nosuch", "/a:/b", null)]
    [DataRow("./tools/less", "/b", "./tools/less")]
    public void Find_Elsewhere_SearchesThePathAsExecvpDoes(string program, string? searchPath, string? expected)
    {
        HashSet<string> programs = ["/b/less", "/usr/bin/less", "./here"];

        Assert.AreEqual(expected, PagerProgramSearch.Find(program, searchPath, false, programs.Contains));
    }
}
