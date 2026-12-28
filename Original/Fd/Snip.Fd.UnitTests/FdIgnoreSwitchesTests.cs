using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with the switches that turn ignore files off and on, in a repository and in the same tree without one.
/// Each file is named after the one ignore file that names it, and each expected list was measured on fd 10.5.2 on the same trees.
/// </summary>
[TestClass]
public sealed class FdIgnoreSwitchesTests
{
    private const string Listed = "kept up-git";
    private const string ListedOutside = "exclude git git-global kept up-git";
    private const string NoIgnoreFileRead = "exclude fd-global fdignore git git-global ignore kept up-git up-ignore";
    private const string Everything = ".hid " + NoIgnoreFileRead;

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTrees()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-switches-" + Guid.NewGuid().ToString("N"));
        Write(".gitignore", "up-git");
        Write(".ignore", "up-ignore");
        Write("home/.gitconfig", "[core]\n\texcludesFile = ~/ex");
        Write("home/ex", "git-global");
        Write("home/.config/fd/ignore", "fd-global");
        Write("roaming/fd/ignore", "fd-global");
        Write("repo/.git/info/exclude", "exclude");
        foreach (string directory in new[] { "repo", "plain" })
        {
            Write(directory + "/.gitignore", "git");
            Write(directory + "/.ignore", "ignore");
            Write(directory + "/.fdignore", "fdignore");
            foreach (string name in Everything.Split(' '))
            {
                Write(directory + "/" + name, "x");
            }
        }
    }

    [TestCleanup]
    public void DeleteTrees() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("", Listed, ListedOutside)]
    [DataRow("-I", NoIgnoreFileRead, NoIgnoreFileRead)]
    [DataRow("--no-ignore-vcs", ListedOutside, ListedOutside)]
    [DataRow("--no-global-ignore-file", "fd-global kept up-git", "exclude fd-global git git-global kept up-git")]
    [DataRow("--no-require-git", "kept", "exclude kept")]
    [DataRow("--no-ignore-parent", "kept up-git up-ignore", "exclude git git-global kept up-git up-ignore")]
    [DataRow("--no-ignore-vcs --no-require-git", ListedOutside, ListedOutside)]
    [DataRow("--no-ignore-parent --no-require-git", "kept up-git up-ignore", "exclude kept up-git up-ignore")]
    [DataRow("--no-ignore-vcs --no-global-ignore-file", "exclude fd-global git git-global kept up-git", "exclude fd-global git git-global kept up-git")]
    public void Run_SwitchThatTurnsIgnoreFilesOff_ShowsWhatOnlyThoseFilesName(string switches, string inRepository, string outside)
    {
        Assert.AreEqual(inRepository, Find("repo", switches));
        Assert.AreEqual(outside, Find("plain", switches));
    }

    [TestMethod]
    [DataRow("-I --ignore", Listed, ListedOutside)]
    [DataRow("--ignore -I", NoIgnoreFileRead, NoIgnoreFileRead)]
    [DataRow("--no-ignore-vcs --ignore-vcs", Listed, ListedOutside)]
    [DataRow("--ignore-vcs --no-ignore-vcs", ListedOutside, ListedOutside)]
    [DataRow("--no-require-git --require-git", Listed, ListedOutside)]
    [DataRow("--require-git --no-require-git", "kept", "exclude kept")]
    [DataRow("--no-ignore-parent --ignore-parent", Listed, ListedOutside)]
    [DataRow("--ignore-parent --no-ignore-parent", "kept up-git up-ignore", "exclude git git-global kept up-git up-ignore")]
    [DataRow("-H --no-hidden", Listed, ListedOutside)]
    [DataRow("--no-hidden -H", ".hid " + Listed, ".hid " + ListedOutside)]
    [DataRow("--no-ignore-vcs --ignore", ListedOutside, ListedOutside)]
    [DataRow("-I --no-require-git --ignore-vcs", NoIgnoreFileRead, NoIgnoreFileRead)]
    public void Run_SwitchAndTheOneThatUndoesIt_TheLastGivenWins(string switches, string inRepository, string outside)
    {
        Assert.AreEqual(inRepository, Find("repo", switches));
        Assert.AreEqual(outside, Find("plain", switches));
    }

    [TestMethod]
    [DataRow("-u", Everything, Everything)]
    [DataRow("-uu", Everything, Everything)]
    [DataRow("--unrestricted -uH", Everything, Everything)]
    [DataRow("-u --no-hidden", NoIgnoreFileRead, NoIgnoreFileRead)]
    [DataRow("--no-hidden -u", NoIgnoreFileRead, NoIgnoreFileRead)]
    [DataRow("-u --ignore", ".hid " + Listed, ".hid " + ListedOutside)]
    [DataRow("--ignore -u", ".hid " + Listed, ".hid " + ListedOutside)]
    [DataRow("--no-hidden --ignore -u", Listed, ListedOutside)]
    [DataRow("-u --no-hidden -H", Everything, Everything)]
    [DataRow("--ignore -u -I", Everything, Everything)]
    public void Run_Unrestricted_GivesWayToNoHiddenAndIgnoreInEitherOrder(string switches, string inRepository, string outside)
    {
        Assert.AreEqual(inRepository, Find("repo", switches));
        Assert.AreEqual(outside, Find("plain", switches));
    }

    private string At(string path) => Path.Join([root, .. path.Split('/')]);

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(path))!);
        File.WriteAllText(At(path), content + "\n");
    }

    private string? ReadVariable(string name) => name switch
    {
        "HOME" or "USERPROFILE" => At("home"),
        "APPDATA" => At("roaming"),
        "GIT_CONFIG_SYSTEM" => At("no-system-configuration"),
        _ => null,
    };

    /// <summary>Runs the command and shows its results on one line, without git's folder and the ignore files themselves.</summary>
    private string Find(string workingDirectory, string switches)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdGlobalIgnoreFiles globalIgnoreFiles = new(
            new DiskIgnoreFileSystem(), ReadVariable, _ => string.Empty, RegularFileCheck.LeadsToRegularFile, OperatingSystem.IsWindows());
        FdSearch search = new(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), globalIgnoreFiles, FdEntryInspector.ForCurrentPlatform, TimeProvider.System);
        string[] arguments = switches.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        int exitCode = new FdCommand(search, () => At(workingDirectory)).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
        return string.Join(' ', output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(line => line == ".hid" || line[0] != '.'));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("")]
    [DataRow("--ignore-file ../stars")]
    public void Run_IgnoreLineOfDoubleStarAndBackslashOnWindows_IgnoresEverything(string switches)
    {
        Write("stars", "**\\");
        Write("plain/.ignore", switches.Length == 0 ? "**\\" : string.Empty);

        Assert.AreEqual(string.Empty, Find("plain", switches));
    }
}
