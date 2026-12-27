using System.Runtime.InteropServices;

namespace Snip.Eza.Code.Walking;

/// <summary>
/// Pins <see cref="GitIgnoredPaths"/> to what eza 0.23.5's Windows and Linux builds left out of <c>--code</c> for each
/// pattern in the <c>.gitignore</c> at the top.
/// </summary>
[TestClass]
public sealed class GitIgnoredPathsTests
{
    private const int OwnerMayReadAndWrite = 0x180;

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
        fixture.Environment["HOME"] = fixture.PathOf("home");

        Assert.IsTrue(IsIgnored(fixture, "a.py", windows));
        Assert.IsFalse(IsIgnored(fixture, "b.rs", windows));
    }

    [TestMethod]
    public void IsIgnored_HomeNamedByUserProfileAlone_IsFoundOnWindowsOnly()
    {
        using CodeFixture fixture = new CodeFixture().Repository().File("home/.config/git/ignore", "b.rs\n");
        fixture.Environment["USERPROFILE"] = fixture.PathOf("home");

        Assert.IsTrue(IsIgnored(fixture, "b.rs", windows: true));
        Assert.IsFalse(IsIgnored(fixture, "b.rs", windows: false));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void IsIgnored_GitConfigGlobal_IsNotHeeded(bool windows)
    {
        using CodeFixture fixture = new CodeFixture().Repository()
            .File("mine", "a.py\n").File("global", "[core]\n\texcludesFile = ../mine\n");
        fixture.Environment["GIT_CONFIG_GLOBAL"] = fixture.PathOf("global");

        Assert.IsFalse(IsIgnored(fixture, "a.py", windows));
    }

    [TestMethod]
    public void Open_MalformedUserConfiguration_IsNull()
    {
        using CodeFixture fixture = new CodeFixture().Repository().File("home/.gitconfig", "[core\n").File(".gitignore", "a.py\n");
        fixture.Environment["HOME"] = fixture.PathOf("home");

        Assert.IsNull(GitIgnoredPaths.Open(fixture.Root, fixture.ReadEnvironmentVariable, windows: false));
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

    /// <summary>eza waits for ever on a named pipe; snip passes over it (ADR-0383).</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow(".git/config")]
    [DataRow(".git/info/exclude")]
    [DataRow(".gitignore")]
    [DataRow("home/.gitconfig")]
    [DataRow("home/.config/git/ignore")]
    public void IsIgnored_UnixNamedPipeOrDeviceInPlaceOfAFile_IsPassedOver(string file)
    {
        foreach (string target in new[] { "/dev/zero", "pipe" })
        {
            using CodeFixture fixture = new CodeFixture().Repository();
            fixture.Environment["HOME"] = fixture.PathOf("home");
            Assert.AreEqual(0, MakeNamedPipe(fixture.PathOf("pipe"), OwnerMayReadAndWrite));
            Directory.CreateDirectory(Path.GetDirectoryName(fixture.PathOf(file))!);
            File.CreateSymbolicLink(fixture.PathOf(file), target == "pipe" ? fixture.PathOf(target) : target);

            Assert.IsFalse(IsIgnored(fixture, "a.rs", windows: false), target);
        }
    }

    [TestMethod]
    public void IsIgnored_ConfigurationThatCannotBeRead_CountsAsEmpty()
    {
        using CodeFixture fixture = new CodeFixture().Repository().File(".git/config", "[core]\n\tignorecase = true\n").File(".gitignore", "C.RS\n");
        using FileStream held = new(fixture.PathOf(".git/config"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.IsFalse(IsIgnored(fixture, "c.rs", windows: false));
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_MkFifo")]
    private static extern int MakeNamedPipe([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int mode);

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
