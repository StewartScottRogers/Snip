namespace Snip.Miller;

/// <summary>Pins the search measured with mlr 6.24.0 on Windows and read in Go's <c>exec.LookPath</c>. The folders are names only: nothing is read from the disk.</summary>
[TestClass]
public sealed class MillerProgramSearchTests
{
    // Fully qualified on the platform the test runs on, and without the colon that separates PATH outside Windows.
    private static readonly string Root = OperatingSystem.IsWindows() ? @"\\server\share" : "/root";
    private static readonly string One = Path.Join(Root, "one");
    private static readonly string Two = Path.Join(Root, "two");
    private static readonly string Current = Path.Join(Root, "current");

    [TestMethod]
    [DataRow(true, "./tool")]
    [DataRow(true, @"c:tool")]
    [DataRow(false, "./tool")]
    public void Find_NameWithADirectory_GivesItBack(bool onWindows, string program) =>
        Assert.AreEqual(program, Search(onWindows, [], []).Find(program));

    [TestMethod]
    public void Find_OffWindows_GivesTheFirstDirectorysProgram() =>
        Assert.AreEqual(Path.Join(One, "tool"), Search(false, WithPath($"{One}:{Two}"), [Path.Join(Two, "tool"), Path.Join(One, "tool"), Path.Join(Current, "tool")]).Find("tool"));

    [TestMethod]
    public void Find_OffWindowsInAnEmptyDirectory_IsRefused() =>
        Assert.IsNull(Search(false, WithPath($":{Two}"), [Path.Join(".", "tool"), Path.Join(Two, "tool")]).Find("tool"));

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Find_NoPath_FindsNothing(bool onWindows) => Assert.IsNull(Search(onWindows, [], [Path.Join(One, "tool")]).Find("tool"));

    [TestMethod]
    [DataRow(null, "tool", "tool.bat")]
    [DataRow("", "tool", "tool.bat")]
    [DataRow(".exe;BAT", "tool", "tool.BAT")]
    [DataRow(".exe", "tool", null)]
    [DataRow(".exe", "tool.bat", "tool.bat")]
    [DataRow(".bat", "a.b", "a.b.bat")]
    public void Find_OnWindows_AddsTheExtensionsOfPathext(string? extensions, string program, string? expected)
    {
        Dictionary<string, string> variables = WithPath(One);
        if (extensions is not null)
        {
            variables["PATHEXT"] = extensions;
        }

        string? found = Search(true, variables, [Path.Join(One, "tool.bat"), Path.Join(One, "tool.BAT"), Path.Join(One, "a.b.bat")]).Find(program);

        Assert.AreEqual(expected is null ? null : Path.Join(One, expected), found);
    }

    [TestMethod]
    public void Find_OnWindows_ReadsQuotedDirectoriesAndLeavesOutEmptyOnes()
    {
        string quoted = Path.Join(Root, "a;b");

        Assert.AreEqual(Path.Join(quoted, "tool.exe"), Search(true, WithPath($";{One};\"{quoted}\";"), [Path.Join(quoted, "tool.exe")]).Find("tool"));
    }

    [TestMethod]
    [DataRow("one", false, null)]
    [DataRow("one", true, "one")]
    [DataRow("current", false, "current")]
    [DataRow(null, false, null)]
    public void Find_OnWindowsWithAProgramInTheCurrentDirectory_IsRefusedUnlessPathGivesIt(string? directory, bool leavesOutCurrentDirectory, string? expected)
    {
        Dictionary<string, string> variables = directory is null ? [] : WithPath(Path.Join(Root, directory));
        if (leavesOutCurrentDirectory)
        {
            variables["NoDefaultCurrentDirectoryInExePath"] = "1";
        }

        string? found = Search(true, variables, [Path.Join(One, "tool.exe"), Path.Join(Current, "tool.exe")]).Find("tool");

        Assert.AreEqual(expected is null ? null : Path.Join(Root, expected, "tool.exe"), found);
    }

    [TestMethod]
    [DataRow(true, "tool", "tool.exe", null, true)]
    [DataRow(true, "tool", "tool.exe", "one", true)]
    [DataRow(true, "tool", "tool.exe", "two", false)]
    [DataRow(true, "tool.exe", "tool.exe", null, true)]
    [DataRow(true, "tool", "tool.bat", null, false)]
    [DataRow(false, "tool", "tool", null, true)]
    [DataRow(false, "tool", "tool", "two", false)]
    public void FindStartName_GivesTheNameOnlyWhenItFindsTheSameFile(bool onWindows, string program, string file, string? alsoIn, bool givesName)
    {
        string found = Path.Join(One, file);
        string[] programs = alsoIn is null ? [found] : [found, Path.Join(Root, alsoIn, file)];

        string? start = Search(onWindows, WithPath(One), programs).FindStartName(program, One, [One, Two]);

        Assert.AreEqual(givesName ? program : found, start);
    }

    [TestMethod]
    public void FindStartName_PathChangedByTheRun_GivesThePath() =>
        Assert.AreEqual(Path.Join(One, "tool"), Search(false, WithPath(One), [Path.Join(One, "tool")]).FindStartName("tool", Two, []));

    [TestMethod]
    [DataRow("tool", null)]
    [DataRow("./tool", "./tool")]
    public void FindStartName_NothingToFind_AnswersAsFind(string program, string? expected) =>
        Assert.AreEqual(expected, Search(false, WithPath(One), []).FindStartName(program, One, []));

    private static Dictionary<string, string> WithPath(string path) => new() { ["PATH"] = path };

    private static MillerProgramSearch Search(bool onWindows, Dictionary<string, string> variables, string[] programs) =>
        new(onWindows, variables.GetValueOrDefault, () => Current, programs.Contains);
}
