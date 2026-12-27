using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.Configuration;

/// <summary>Which files outside a repository eza 0.23.5 reads, as measured on its Linux and Windows builds.</summary>
[TestClass]
public sealed class GitUserFileSearchTests : IDisposable
{
    private static readonly string UnixSystemFile = Path.GetFullPath("/etc/gitconfig");

    private readonly string root = Path.Join(Path.GetTempPath(), "snip-eza-user-files-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string> environment = new(StringComparer.Ordinal);

    public GitUserFileSearchTests() => Directory.CreateDirectory(root);

    public void Dispose() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void WithoutExcludes_Unix_ReadsTheSystemsFileTheOneInConfigAndGitconfig()
    {
        SetVariable("HOME", "home");
        Write("home/.gitconfig");
        Write("home/.config/git/config");

        AssertFiles(Unix(), UnixSystemFile, Of("home/.config/git/config"), Of("home/.gitconfig"));
    }

    [TestMethod]
    public void WithoutExcludes_UnixWithNoVariables_LeavesTheSystemsFile()
    {
        SetVariable("USERPROFILE", "profile");
        Write("profile/.gitconfig");

        AssertFiles(Unix(), UnixSystemFile);
    }

    [TestMethod]
    public void WithoutExcludes_UnixConfigurationHome_IsTheOnlyPlaceAndAnEmptyOneIsNone()
    {
        SetVariable("HOME", "home");
        SetVariable("XDG_CONFIG_HOME", "xdg");
        Write("home/.config/git/config");

        AssertFiles(Unix(), UnixSystemFile);
        Write("xdg/git/config");
        AssertFiles(Unix(), UnixSystemFile, Of("xdg/git/config"));
        environment["XDG_CONFIG_HOME"] = string.Empty;
        AssertFiles(Unix(), UnixSystemFile);
    }

    [TestMethod]
    public void WithoutExcludes_WindowsHomes_TheFirstWithTheFileCounts()
    {
        SetWindowsHomes();
        Write("profile/.gitconfig");
        AssertFiles(Windows(), Of("profile/.gitconfig"));

        Write("drive/.gitconfig");
        AssertFiles(Windows(), Of("drive/.gitconfig"));

        Write("home/.gitconfig");
        AssertFiles(Windows(), Of("home/.gitconfig"));
    }

    [TestMethod]
    public void WithoutExcludes_WindowsConfigurationDirectories_TheFirstWithTheFileCounts()
    {
        SetWindowsHomes();
        SetVariable("XDG_CONFIG_HOME", "xdg");
        SetVariable("APPDATA", "roaming");
        SetVariable("LOCALAPPDATA", "local");
        string[] lowestFirst = ["profile/.config/git/config", "drive/.config/git/config", "home/.config/git/config", "local/git/config", "roaming/git/config", "xdg/git/config"];

        foreach (string file in lowestFirst)
        {
            Write(file);
            AssertFiles(Windows(), Of(file));
        }
    }

    [TestMethod]
    [DataRow("cmd", "git.exe")]
    [DataRow("bin", "git.cmd")]
    public void WithoutExcludes_WindowsSystem_IsThatOfTheGitOnPathAboveTheOneInProgramData(string directory, string program)
    {
        Write($"git/{directory}/{program}");
        environment["PATH"] = $"relative;;\"{Of("nothing")}\";{Of("git/" + directory)}" + Path.DirectorySeparatorChar;
        SetVariable("PROGRAMDATA", "programdata");
        Write("programdata/Git/config");
        AssertFiles(Windows(), Of("programdata/Git/config"));

        Write("git/mingw64/etc/gitconfig");
        AssertFiles(Windows(), Of("programdata/Git/config"), Of("git/mingw64/etc/gitconfig"));

        Write("git/etc/gitconfig");
        AssertFiles(Windows(), Of("programdata/Git/config"), Of("git/etc/gitconfig"));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void WithoutExcludes_GitConfigGlobalAndSystem_ReplaceTheFilesUnlessNotRead(bool windows)
    {
        SetVariable("HOME", "home");
        SetVariable("GIT_CONFIG_GLOBAL", "global");
        SetVariable("GIT_CONFIG_SYSTEM", "system");
        Write("home/.gitconfig");

        AssertFiles(Search(windows, readsGitVariables: true), Of("system"), Of("global"));
        AssertFiles(Search(windows, readsGitVariables: false), windows ? [Of("home/.gitconfig")] : [UnixSystemFile, Of("home/.gitconfig")]);
    }

    [TestMethod]
    public void WithoutExcludes_EmptyGitVariables_LeaveNoSystemsFileOnUnixOnly()
    {
        SetVariable("HOME", "home");
        Write("home/.gitconfig");
        Write("git/cmd/git.exe");
        Write("git/etc/gitconfig");
        SetVariable("PATH", "git/cmd");
        environment["GIT_CONFIG_GLOBAL"] = string.Empty;
        environment["GIT_CONFIG_SYSTEM"] = string.Empty;

        AssertFiles(Unix(), Of("home/.gitconfig"));
        AssertFiles(Windows(), Of("git/etc/gitconfig"), Of("home/.gitconfig"));
    }

    [TestMethod]
    [DataRow("1", false)]
    [DataRow("2", false)]
    [DataRow("yes", false)]
    [DataRow("True", false)]
    [DataRow("on", false)]
    [DataRow("0", true)]
    [DataRow("false", true)]
    [DataRow("no", true)]
    [DataRow("abc", true)]
    [DataRow("", true)]
    public void WithoutExcludes_GitConfigNoSystem_DropsTheSystemsFileWhenItSaysYes(string value, bool read)
    {
        environment["GIT_CONFIG_NOSYSTEM"] = value;

        AssertFiles(Unix(), read ? [UnixSystemFile] : []);
        AssertFiles(Search(windows: false, readsGitVariables: false), UnixSystemFile);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void For_NoSetting_TakesTheIgnoreFileOfTheConfigurationDirectory(bool windows)
    {
        SetVariable("HOME", "home");
        Assert.IsNull(ExcludesFile(windows));

        Write("home/.config/git/ignore");
        Assert.AreEqual(Of("home/.config/git/ignore"), ExcludesFile(windows));
    }

    [TestMethod]
    [DataRow("excludesFile = ~/list", "home/list")]
    [DataRow("excludesFile = \"~/a b/list\"", "home/a b/list")]
    [DataRow("excludesFile = ~/a b/list # comment", "home/a b/list")]
    [DataRow("excludesFile = rel/list", "tree/rel/list")]
    [DataRow("excludesFile = ~/one\nexcludesFile = ~/two", "home/two")]
    [DataRow("excludesFile =", null)]
    [DataRow("excludesFile", null)]
    public void For_Setting_IsReadAsGitReadsIt(string setting, string? expected)
    {
        SetVariable("HOME", "home");
        Write("home/.config/git/ignore");
        Write("home/.gitconfig", $"[core]\n{setting}\n");

        Assert.AreEqual(expected is null ? null : Of(expected), ExcludesFile(windows: false));
    }

    [TestMethod]
    public void For_SettingInAnIncludedFileOfTheHomeDirectory_IsRead()
    {
        SetVariable("HOME", "home");
        Write("home/.gitconfig", "[include]\npath = ~/more\n");
        Write("home/more", "[core]\nexcludesFile = ~/list\n");

        Assert.AreEqual(Of("home/list"), ExcludesFile(windows: false));
    }

    [TestMethod]
    public void For_RepositorysOwnSetting_Wins()
    {
        SetVariable("HOME", "home");
        Write("home/.gitconfig", "[core]\nexcludesFile = ~/users\n");
        Write("tree/.git/config", "[core]\nexcludesFile = ~/own\n");

        Assert.AreEqual(Of("home/own"), ExcludesFile(windows: false));
    }

    [TestMethod]
    public void For_MalformedConfiguration_HasNoExcludesFile()
    {
        SetVariable("HOME", "home");
        Write("home/.config/git/ignore");
        Write("home/.gitconfig", "[junk\n");

        Assert.IsNull(ExcludesFile(windows: false));
    }

    [TestMethod]
    public void For_ExcludesFileThatCannotBeRead_HasNone()
    {
        SetVariable("HOME", "home");
        Write("home/.config/git/ignore");
        using FileStream held = new(Of("home/.config/git/ignore"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.IsNull(ExcludesFile(windows: false));
    }

    private string? ExcludesFile(bool windows) =>
        Search(windows, readsGitVariables: true).For(new GitRepositoryLocation(Of("tree"), Of("tree/.git"), Of("tree/.git"))).ExcludesFile;

    private string Of(string path) => Path.Join([root, .. path.Split('/')]);

    private void SetVariable(string name, string path) => environment[name] = Of(path);

    private void SetWindowsHomes()
    {
        string drive = Of("drive");
        string volume = Path.GetPathRoot(drive)!;
        SetVariable("HOME", "home");
        environment["HOMEDRIVE"] = volume;
        environment["HOMEPATH"] = drive[volume.Length..];
        SetVariable("USERPROFILE", "profile");
    }

    private void Write(string path, string text = "")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Of(path))!);
        File.WriteAllText(Of(path), text);
    }

    private GitUserFileSearch Search(bool windows, bool readsGitVariables) => new(environment.GetValueOrDefault, windows, readsGitVariables);

    private GitUserFileSearch Unix() => Search(windows: false, readsGitVariables: true);

    private GitUserFileSearch Windows() => Search(windows: true, readsGitVariables: true);

    private static void AssertFiles(GitUserFileSearch search, params string[] expected) =>
        CollectionAssert.AreEqual(expected, search.WithoutExcludes.ConfigurationFiles.ToArray());
}
