using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.UserSettings;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with git's global excludes file and fd's own global ignore file. Each expected list was measured on
/// fd 10.5.2, on Windows and on Linux, on the same tree. The user's folders are all below a temporary directory.
/// </summary>
[TestClass]
public sealed class FdGlobalIgnoreFilesTests
{
    private const string Everything = "a b c sub sub/a sub/b";
    private const string EverythingButA = "b c sub sub/b";

    private readonly Dictionary<string, string> variables = [];

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-global-" + Guid.NewGuid().ToString("N"));
        foreach (string file in new[] { "repo/a", "repo/b", "repo/c", "repo/sub/a", "repo/sub/b", "plain/a", "plain/b", "plain/c" })
        {
            Write(file, "x");
        }

        Directory.CreateDirectory(At("repo/.git"));
        Directory.CreateDirectory(At("home"));
        variables[HomeVariable] = At("home");
        variables["APPDATA"] = At("roaming");
        variables["GIT_CONFIG_SYSTEM"] = At("no-system-configuration");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    private static string HomeVariable => OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME";

    private static string FdIgnoreFile => OperatingSystem.IsWindows() ? "roaming/fd/ignore" : "home/.config/fd/ignore";

    [TestMethod]
    public void Run_ConfiguredExcludesFileInARepository_IsAppliedUnlessNoIgnore()
    {
        ConfigureExcludes("~/ex");
        Write("home/ex", "a\n");

        Assert.AreEqual(EverythingButA, Find("repo"));
        Assert.AreEqual(Everything, Find("repo", "-I"));
        Assert.AreEqual(".git b c sub", Find("repo", "-H", "-d1"));
    }

    [TestMethod]
    public void Run_ExcludesFile_AppliesOnlyInsideARepository()
    {
        Write("home/.config/git/ignore", "a\n");

        Assert.AreEqual("a b c", Find("plain"));
        Assert.AreEqual("../plain/a ../plain/b ../plain/c", Find("repo", ".", "../plain"));
        Assert.AreEqual("../repo/b ../repo/c ../repo/sub ../repo/sub/b", Find("plain", ".", "../repo"));
    }

    [TestMethod]
    [DataRow("home/.config/git/ignore", null, null)]
    [DataRow("xdg/git/ignore", "XDG_CONFIG_HOME", "xdg")]
    [DataRow("xdg/git/ignore", "XDG_CONFIG_HOME", "../xdg")]
    [DataRow("home/.config/git/ignore", "XDG_CONFIG_HOME", "")]
    public void Run_NoExcludesFileConfigured_ReadsGitIgnoreInTheConfigurationDirectory(string file, string? variable, string? value)
    {
        Write(file, "a\n");
        SetVariable(variable, value);

        Assert.AreEqual(EverythingButA, Find("repo"));
    }

    [TestMethod]
    [DataRow("GIT_CONFIG_GLOBAL")]
    [DataRow("GIT_CONFIG_SYSTEM")]
    public void Run_ExcludesFileNamedInAConfigurationFileAVariableNames_IsApplied(string variable)
    {
        Write("other-configuration", "[core]\nexcludesfile=~/ex\n");
        Write("home/ex", "a\n");
        variables[variable] = At("other-configuration");

        Assert.AreEqual(EverythingButA, Find("repo"));
    }

    [TestMethod]
    public void Run_RelativeExcludesFile_StartsAtTheWorkingDirectory()
    {
        ConfigureExcludes("rel/ex");
        Write("repo/rel/ex", "a\n");

        Assert.AreEqual("b c rel rel/ex sub sub/b", Find("repo"));
        Assert.AreEqual("a b", Find("repo/sub"));
    }

    [TestMethod]
    [DataRow("[include]")]
    [DataRow("[includeIf \"gitdir:**\"]")]
    public void Run_ExcludesFileInAnIncludedConfigurationFile_IsNotFound(string section)
    {
        Write("home/.gitconfig", $"{section}\n\tpath = included\n");
        Write("home/included", "[core]\n\texcludesFile = ~/ex\n");
        Write("home/ex", "a\n");

        Assert.AreEqual(Everything, Find("repo"));
    }

    [TestMethod]
    public void Run_ExcludesFileThatIsMissingOrAFolder_SkipsNothingAndSaysNothing()
    {
        Write("home/.config/git/ignore", "a\n");
        ConfigureExcludes("~/ex");
        Assert.AreEqual(Everything, Find("repo", "--show-errors"));

        Directory.CreateDirectory(At("home/ex"));
        Assert.AreEqual(Everything, Find("repo", "--show-errors"));
    }

    [TestMethod]
    [DataRow(".gitignore", "!a", "a c sub sub/a")]
    [DataRow(".ignore", "!a", "a c sub sub/a")]
    [DataRow(".fdignore", "!b", EverythingButA)]
    public void Run_IgnoreFileInTheTree_OverridesTheExcludesFile(string file, string content, string expected)
    {
        ConfigureExcludes("~/ex");
        Write("home/ex", "a\nb\n");
        Write("repo/" + file, content + "\n");

        Assert.AreEqual(expected, Find("repo"));
    }

    [TestMethod]
    public void Run_AnchoredPatternInTheExcludesFile_StartsAtTheWorkingDirectory()
    {
        ConfigureExcludes("~/ex");
        Write("home/ex", "/a\n");

        Assert.AreEqual("b c sub sub/a sub/b", Find("repo"));
        Assert.AreEqual("b", Find("repo/sub"));
        Assert.AreEqual("sub/a sub/b", Find("repo", ".", "sub"));
    }

    [TestMethod]
    public void Run_FdsOwnGlobalIgnoreFile_AppliesOutsideARepositoryTooUnlessNoIgnore()
    {
        Write(FdIgnoreFile, "a\n");

        Assert.AreEqual(EverythingButA, Find("repo"));
        Assert.AreEqual("b c", Find("plain"));
        Assert.AreEqual(Everything, Find("repo", "-I"));
    }

    [TestMethod]
    [DataRow("a\n")]
    [DataRow("a{\n")]
    public void Run_UserSettingsAreIgnored_AppliesGitsExcludesFileButNotFdsOwn(string ignored)
    {
        Write(FdIgnoreFile, ignored);

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        Assert.AreEqual((0, "a b c", string.Empty), Run("plain"));

        ConfigureExcludes("~/ex");
        Write("home/ex", "a\n");
        Assert.AreEqual(EverythingButA, Find("repo"));
    }

    [TestMethod]
    public void Run_FdsOwnGlobalIgnoreFile_HasTheLowestPrecedence()
    {
        Write(FdIgnoreFile, "a\nb\n");
        ConfigureExcludes("~/ex");
        Write("home/ex", "!b\n");
        Assert.AreEqual(EverythingButA, Find("repo"));

        Write("repo/.gitignore", "!a\nb\n");
        Assert.AreEqual("a c sub sub/a", Find("repo"));
    }

    [TestMethod]
    public void Run_BadLineInFdsOwnGlobalIgnoreFile_IsReportedOnceAndTheRestApplies()
    {
        Write(FdIgnoreFile, "a{\nb\n");
        string expectedError = $"[fd error]: Malformed pattern in global ignore file. {At(FdIgnoreFile)}: "
            + "line 1: error parsing glob 'a{': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?).\n";

        (int exitCode, string output, string error) = Run("repo", ".", "sub", "../plain");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("sub/a ../plain/a ../plain/c", output);
        Assert.AreEqual(expectedError, error);
    }

    [TestMethod]
    public void Run_GlobalFilesThatAreNotRegularFiles_AreNeverOpened()
    {
        Write("home/.config/git/ignore", "a\n");
        Write(FdIgnoreFile, "b\n");
        FdGlobalIgnoreFiles files = new(new DiskIgnoreFileSystem(), variables.GetValueOrDefault, _ => string.Empty, _ => false, OperatingSystem.IsWindows());

        (_, string output, string error) = Run(files, new RefusingGlobalFiles(At("repo")), "repo");

        Assert.AreEqual(Everything, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow(true, "APPDATA", "/roaming", "/roaming/fd/ignore")]
    [DataRow(true, "APPDATA", "../roaming", "../roaming/fd/ignore")]
    [DataRow(true, "APPDATA", "", "/account/ApplicationData/fd/ignore")]
    [DataRow(true, "XDG_CONFIG_HOME", "/xdg", "/account/ApplicationData/fd/ignore")]
    [DataRow(false, "XDG_CONFIG_HOME", "/xdg", "/xdg/fd/ignore")]
    [DataRow(false, "XDG_CONFIG_HOME", "../xdg", "/account/UserProfile/.config/fd/ignore")]
    [DataRow(false, "XDG_CONFIG_HOME", "", "/account/UserProfile/.config/fd/ignore")]
    [DataRow(false, "HOME", "/h", "/h/.config/fd/ignore")]
    [DataRow(false, "HOME", "", "/account/UserProfile/.config/fd/ignore")]
    [DataRow(false, "APPDATA", "/roaming", "/account/UserProfile/.config/fd/ignore")]
    public void LocateFdIgnore_OnEachPlatform_ReadsItsOwnVariablesThenTheAccount(bool windows, string variable, string value, string expected)
    {
        FdGlobalIgnoreFiles files = InMemory(windows, name => name == variable ? value : null, folder => "/account/" + folder);

        Assert.AreEqual(expected, files.LocateFdIgnore(root)?.Replace(Path.DirectorySeparatorChar, '/'));
    }

    [TestMethod]
    [DataRow(true, "USERPROFILE", "/h", "/h/.config/git/ignore")]
    [DataRow(true, "HOME", "/h", "/account/UserProfile/.config/git/ignore")]
    [DataRow(false, "HOME", "/h", "/h/.config/git/ignore")]
    [DataRow(false, "HOME", "", "/account/UserProfile/.config/git/ignore")]
    public void LocateGitExcludes_OnEachPlatform_ReadsItsHomeVariableThenTheAccount(bool windows, string variable, string value, string expected)
    {
        FdGlobalIgnoreFiles files = InMemory(windows, name => name == variable ? value : null, folder => "/account/" + folder);

        Assert.AreEqual(expected, files.LocateGitExcludes(root)?.Replace(Path.DirectorySeparatorChar, '/'));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Locate_NoVariableAndNoAccountFolder_IsNull(bool windows)
    {
        FdGlobalIgnoreFiles files = InMemory(windows, _ => null, _ => string.Empty);

        Assert.IsNull(files.LocateFdIgnore(root));
        Assert.IsNull(files.LocateGitExcludes(root));
    }

    [TestMethod]
    [DataRow(Environment.SpecialFolder.UserProfile)]
    [DataRow(Environment.SpecialFolder.ApplicationData)]
    public void ReadAccountFolder_OfWhoeverRunsThis_IsEmptyOrAFullPath(Environment.SpecialFolder folder)
    {
        string? found = FdGlobalIgnoreFiles.ReadAccountFolder(folder);
        bool isEmptyOrFull = string.IsNullOrEmpty(found) || Path.IsPathFullyQualified(found);

        Assert.IsTrue(isEmptyOrFull);
    }

    private static FdGlobalIgnoreFiles InMemory(bool windows, Func<string, string?> readVariable, Func<Environment.SpecialFolder, string> readAccountFolder) =>
        new(new RefusingGlobalFiles(string.Empty), readVariable, readAccountFolder, _ => true, windows);

    private string At(string path) => Path.Join([root, .. path.Split('/')]);

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(path))!);
        File.WriteAllText(At(path), content);
    }

    private void ConfigureExcludes(string path) => Write("home/.gitconfig", $"[core]\n\texcludesFile = {path}\n");

    private void SetVariable(string? name, string? value)
    {
        if (name is not null)
        {
            variables[name] = value == "xdg" ? At("xdg") : value!;
        }
    }

    private string Find(string workingDirectory, params string[] arguments)
    {
        (int exitCode, string output, string error) = Run(workingDirectory, arguments);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        return output;
    }

    private (int ExitCode, string Output, string Error) Run(string workingDirectory, params string[] arguments) => Run(
        new(new DiskIgnoreFileSystem(), variables.GetValueOrDefault, _ => string.Empty, RegularFileCheck.LeadsToRegularFile, OperatingSystem.IsWindows()),
        new DiskIgnoreFileSystem(),
        workingDirectory,
        arguments);

    /// <summary>Runs the command and shows its results on one line, with <c>/</c> between names and none after a directory.</summary>
    private (int ExitCode, string Output, string Error) Run(
        FdGlobalIgnoreFiles globalIgnoreFiles, IIgnoreFileSystem ignoreFiles, string workingDirectory, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), ignoreFiles, globalIgnoreFiles, FdEntryInspector.ForCurrentPlatform, TimeProvider.System);
        int exitCode = new FdCommand(search, () => At(workingDirectory)).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        string[] lines = output.ToString().Replace(Path.DirectorySeparatorChar, '/').Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return (exitCode, string.Join(' ', lines.Select(line => line.TrimEnd('/'))), error.ToString());
    }

    /// <summary>The disk below one directory. It has no other file, and fails the test when one named <c>ignore</c> is read.</summary>
    private sealed class RefusingGlobalFiles(string directory) : IIgnoreFileSystem
    {
        private readonly DiskIgnoreFileSystem disk = new();

        public bool Exists(string path) => IsBelow(path) && disk.Exists(path);

        public byte[]? ReadFile(string path)
        {
            Assert.AreNotEqual("ignore", Path.GetFileName(path), path);
            return IsBelow(path) ? disk.ReadFile(path) : null;
        }

        private bool IsBelow(string path) => directory.Length > 0 && path.StartsWith(directory, StringComparison.Ordinal);
    }
}
