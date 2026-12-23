namespace Snip.Eza.Code.Walking;

/// <summary>
/// Pins <see cref="GitIgnoredPaths"/> to what eza 0.23.5's Windows and Linux builds left out of <c>--code</c> for each
/// pattern in the <c>.gitignore</c> at the top.
/// </summary>
[TestClass]
public sealed class GitIgnoredPathsTests
{
    [TestMethod]
    [DataRow("c.rs", "c.rs", true, true)]
    [DataRow("c.rs", "sub/c.rs", true, true)]
    [DataRow("/c.rs", "c.rs", true, false)]
    [DataRow("/c.rs", "sub/c.rs", false, false)]
    [DataRow("/sub/", "sub/c.rs", true, false)]
    [DataRow("sub/", "sub/c.rs", true, true)]
    [DataRow("sub/c.rs", "sub/c.rs", true, false)]
    [DataRow("sub/*.rs", "sub/c.rs", true, false)]
    [DataRow("sub/**", "sub/c.rs", true, false)]
    [DataRow("**/sub/c.rs", "sub/c.rs", true, true)]
    [DataRow("**/sub", "sub/c.rs", true, true)]
    [DataRow("[s]ub", "sub/c.rs", true, true)]
    [DataRow("C.RS", "c.rs", false, false)]
    [DataRow("c.rs/", "c.rs", false, false)]
    [DataRow("*\n!*.rs", "sub/c.rs", false, false)]
    [DataRow("*\n!sub", "sub/a.py", true, true)]
    [DataRow("c.*\n!c.rs", "c.rs", false, false)]
    [DataRow("#c.rs", "c.rs", false, false)]
    [DataRow("c.rs  ", "c.rs", true, true)]
    [DataRow("zz", "c.rs", false, false)]
    public void IsIgnored_PatternAtTheTop_MatchesAsEachBuildDoes(string patterns, string path, bool onUnix, bool onWindows)
    {
        using CodeFixture fixture = new CodeFixture().Repository().File(".gitignore", patterns + "\n");

        Assert.AreEqual(onUnix, IsIgnored(fixture, path, windows: false), "Unix");
        Assert.AreEqual(onWindows, IsIgnored(fixture, path, windows: true), "Windows");
    }

    [TestMethod]
    public void IsIgnored_PatternNamingADirectoryAboveTheRepository_IgnoresEverythingOnWindowsOnly()
    {
        using CodeFixture fixture = new CodeFixture().Repository();
        fixture.File(".gitignore", Path.GetFileName(fixture.Root) + "\n");

        Assert.IsFalse(IsIgnored(fixture, "a.rs", windows: false));
        Assert.IsTrue(IsIgnored(fixture, "a.rs", windows: true));
    }

    [TestMethod]
    public void IsIgnored_GitignoreBelowTheTop_AppliesOnUnixOnly()
    {
        using CodeFixture fixture = new CodeFixture().Repository().File("sub/.gitignore", "c.rs\n");

        Assert.IsTrue(IsIgnored(fixture, "sub/c.rs", windows: false));
        Assert.IsFalse(IsIgnored(fixture, "sub/c.rs", windows: true));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void IsIgnored_ExcludeFileAndGlobalExcludesFile_Apply(bool windows)
    {
        using CodeFixture fixture = new CodeFixture().Repository()
            .File(".git/info/exclude", "a.py\n").File("home/.config/git/ignore", "b.rs\n");
        fixture.Environment["HOME"] = fixture.PathOf("home");

        Assert.IsTrue(IsIgnored(fixture, "a.py", windows));
        Assert.IsTrue(IsIgnored(fixture, "b.rs", windows));
        Assert.IsFalse(IsIgnored(fixture, "c.go", windows));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void IsIgnored_RepositoryNamingItsOwnExcludesFile_UsesIt(bool windows)
    {
        using CodeFixture fixture = new CodeFixture().Repository().File("home/mine", "a.py\n").File("home/.config/git/ignore", "b.rs\n");
        fixture.File(".git/config", "[core]\n\texcludesFile = ~/mine\n");
        fixture.Environment["USERPROFILE"] = fixture.PathOf("home");

        Assert.IsTrue(IsIgnored(fixture, "a.py", windows));
        Assert.IsFalse(IsIgnored(fixture, "b.rs", windows));
    }

    [TestMethod]
    [DataRow("true", true)]
    [DataRow("false", false)]
    public void IsIgnored_IgnoreCaseSetting_DecidesWhetherCaseCounts(string setting, bool expected)
    {
        using CodeFixture fixture = new CodeFixture().Repository()
            .File(".git/config", $"[core]\n\tignorecase = {setting}\n").File(".gitignore", "C.RS\n");

        Assert.AreEqual(expected, IsIgnored(fixture, "c.rs", windows: false));
        Assert.AreEqual(expected, IsIgnored(fixture, "c.rs", windows: true));
    }

    [TestMethod]
    public void Open_OutsideARepository_IsNull()
    {
        using CodeFixture fixture = new CodeFixture().File(".git/config", string.Empty).File(".gitignore", "a.py\n");

        Assert.IsNull(GitIgnoredPaths.Open(fixture.Root, fixture.ReadEnvironmentVariable, windows: false));
    }

    [TestMethod]
    public void Open_DirectoryWithNoRepositoryAbove_IsNull()
    {
        string root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.IsNull(GitIgnoredPaths.Open(root, _ => null, windows: true));
    }

    private static bool IsIgnored(CodeFixture fixture, string path, bool windows) =>
        GitIgnoredPaths.Open(fixture.Root, fixture.ReadEnvironmentVariable, windows)!.IsIgnored(fixture.PathOf(path), isDirectory: false);
}
