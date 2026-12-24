namespace Snip.ProgramStart;

/// <summary>The answers are those of fzf 0.76.0 and gdu 6.0.0 on Linux and Windows, measured with a marker program in each place.</summary>
[TestClass]
public sealed class GoProgramSearchTests
{
    private const string Relative = "exec: \"tool\": cannot run executable found relative to current directory";
    private const string NotFoundOnUnix = "exec: \"tool\": executable file not found in $PATH";
    private const string NotFoundOnWindows = "exec: \"tool\": executable file not found in %PATH%";

    [TestMethod]
    [DataRow("/a:/b", "/b/tool", null)]
    [DataRow("/a", null, NotFoundOnUnix)]
    [DataRow("/text:/dir:/b", "/b/tool", null)]
    [DataRow(":/b", null, Relative)]
    [DataRow(".:/b", null, Relative)]
    [DataRow("sub:/b", null, Relative)]
    [DataRow("/b:.", "/b/tool", null)]
    [DataRow("", null, NotFoundOnUnix)]
    [DataRow(null, null, NotFoundOnUnix)]
    public void Find_NameOnUnix_IsTheFirstInPathUnlessThatIsRelative(string? searchPath, string? path, string? failure)
    {
        ProgramFileSystem files = ProgramFiles.OnUnix(searchPath, "/here/tool", "/app/tool", "./tool", "sub/tool", "text /text/tool", "dir /dir/tool", "/b/tool");

        Assert.AreEqual(new GoProgramLookup(path, failure), new GoProgramSearch(files).Find("tool"));
    }

    [TestMethod]
    [DataRow(@"C:\here\tool.exe", @"C:\a", null, Relative)]
    [DataRow(@"C:\here\tool.exe", @"C:\b", null, Relative)]
    [DataRow(@"C:\here\tool.exe", @"C:\here", @"C:\here\tool.exe", null)]
    [DataRow(@"C:\here\tool", @"C:\b", @"C:\b\tool.exe", null)]
    [DataRow(@"C:\app\tool.exe", @"C:\a", null, NotFoundOnWindows)]
    [DataRow(@"C:\app\tool.exe", @"""C:\a;b"";C:\b", @"C:\b\tool.exe", null)]
    [DataRow(@"C:\app\tool.exe", @";;C:\bat;C:\b", @"C:\bat\tool.bat", null)]
    [DataRow(@".\tool.exe", @".;C:\b", null, Relative)]
    [DataRow(@"\b\tool.exe", @"\b;C:\b", null, Relative)]
    public void Find_NameOnWindows_IsRefusedWhenTheCurrentDirectoryHasIt(string other, string searchPath, string? path, string? failure)
    {
        ProgramFileSystem files = ProgramFiles.OnWindows(new() { ["PATH"] = searchPath }, other, @"C:\b\tool.exe", @"C:\bat\tool.bat");

        Assert.AreEqual(new GoProgramLookup(path, failure), new GoProgramSearch(files).Find("tool"));
    }

    [TestMethod]
    public void Find_NoDefaultCurrentDirectorySet_LooksInPathOnly()
    {
        ProgramFileSystem files = ProgramFiles.OnWindows(
            new() { ["PATH"] = @"C:\b", ["NoDefaultCurrentDirectoryInExePath"] = string.Empty }, @"C:\here\tool.exe", @"C:\b\tool.exe");

        Assert.AreEqual(@"C:\b\tool.exe", new GoProgramSearch(files).Find("tool").Path);
    }

    [TestMethod]
    [DataRow("tool", ".BAT;exe;", @"C:\b\tool.bat")]
    [DataRow("tool", ".PS1", null)]
    [DataRow("my.tool", null, @"C:\b\my.tool")]
    [DataRow("my.other", null, @"C:\b\my.other.exe")]
    public void Find_OnWindows_TriesTheExtensionsInTheirOrder(string name, string? extensions, string? expected)
    {
        Dictionary<string, string> variables = new() { ["PATH"] = @"C:\b" };
        if (extensions is not null)
        {
            variables["PATHEXT"] = extensions;
        }

        ProgramFileSystem files = ProgramFiles.OnWindows(variables, @"C:\b\tool.exe", @"C:\b\tool.bat", @"C:\b\my.tool", @"C:\b\my.tool.exe", @"C:\b\my.other.exe");

        Assert.AreEqual(expected, new GoProgramSearch(files).Find(name).Path);
    }

    [TestMethod]
    [DataRow(@".\tool", @".\tool.exe", null)]
    [DataRow(@"p1\gone", null, @"exec: ""p1\\gone"": executable file not found in %PATH%")]
    [DataRow(@".\gone.exe", @".\gone.exe", null)]
    [DataRow("a:\"", null, @"exec: ""a:\"""": executable file not found in %PATH%")]
    public void Find_PathOnWindows_IsNotLookedForInPath(string program, string? path, string? failure)
    {
        ProgramFileSystem files = ProgramFiles.OnWindows(new() { ["PATH"] = @"C:\" }, @".\tool.exe", @"C:\p1\gone.exe");

        Assert.AreEqual(new GoProgramLookup(path, failure), new GoProgramSearch(files).Find(program));
    }

    [TestMethod]
    public void Find_PathOnUnix_IsGivenBack() =>
        Assert.AreEqual(new GoProgramLookup("./gone", null), new GoProgramSearch(ProgramFiles.OnUnix("/b")).Find("./gone"));
}
