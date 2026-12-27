using Snip.Eza.Git.Objects;
using Snip.Eza.Git.UnitTests.Objects;
using Snip.Ignore;

namespace Snip.Eza.Git.Configuration;

/// <summary>Which <c>includeIf</c> conditions hold, as measured on eza 0.23.5 by what an included excludes file then ignored.</summary>
[TestClass]
public sealed class GitIncludeConditionTests : IDisposable
{
    // The repository is <home>/Work/Repo. The home directory's path has its links followed, as macOS puts one in the temporary directory.
    private readonly string home;
    private readonly string workTree;

    public GitIncludeConditionTests()
    {
        string root = Path.Join(Path.GetTempPath(), "snip-eza-include-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        DiskIgnoreFileSystem disk = new();
        home = disk.FindRealPath(root)!.Replace(@"\\?\", string.Empty, StringComparison.Ordinal);
        workTree = Path.Join(home, "Work", "Repo");
        Directory.CreateDirectory(Path.Join(workTree, ".git"));
        WriteHead("ref: refs/heads/main\n");
    }

    private GitRepositoryLocation Location => new(workTree, Path.Join(workTree, ".git"), Path.Join(workTree, ".git"));

    public void Dispose() => Directory.Delete(home, recursive: true);

    [TestMethod]
    [DataRow("gitdir:{home}/Work/Repo/.git", true)]
    [DataRow("gitdir:{home}/Work/Repo/.git/", false)]
    [DataRow("gitdir:{home}/Work/Repo/", true)]
    [DataRow("gitdir:{home}/Work/Repo", false)]
    [DataRow("gitdir:{home}/Work/", true)]
    [DataRow("gitdir:{home}/Other/", false)]
    [DataRow("gitdir:~/Work/", true)]
    [DataRow("gitdir:~/", true)]
    [DataRow("gitdir:~", false)]
    [DataRow("gitdir:~/work/", false)]
    [DataRow("gitdir/i:~/WORK/", true)]
    [DataRow("gitdir:Work/Repo/.git", true)]
    [DataRow("gitdir:Repo/", true)]
    [DataRow("gitdir:Repo", false)]
    [DataRow("gitdir:.git", true)]
    [DataRow("gitdir:./Work/", true)]
    [DataRow("gitdir:./Work/Repo/.git", true)]
    [DataRow("gitdir:./../Work/", false)]
    [DataRow("gitdir:*", true)]
    [DataRow("gitdir:**", true)]
    [DataRow("gitdir:*/.git", true)]
    [DataRow("gitdir:{home}/*/Repo/.git", true)]
    [DataRow("gitdir:{home}/*/.git", false)]
    [DataRow("gitdir:{home}/**/.git", true)]
    [DataRow("gitdir:{home}/Work/Repo**", false)]
    [DataRow("gitdir:Work/**/.git", true)]
    [DataRow("gitdir:*ork/Repo/.git", true)]
    [DataRow("gitdir:W?rk/[QR]epo/.git", true)]
    [DataRow("gitdir:[!x]ork/Repo/.git", true)]
    [DataRow("gitdir:[a-z]ork/Repo/.git", false)]
    [DataRow("gitdir/i:[A-Z]ORK/Repo/.git", true)]
    [DataRow("gitdir:W\\ork/Repo/.git", true)]
    [DataRow("gitdir:Work/Repo?.git", false)]
    [DataRow("gitdir:Work[/]Repo/.git", false)]
    [DataRow("gitdir:~/Work/{Repo,x}/", false)]
    [DataRow("gitdir:[z-a]*", false)]
    [DataRow("gitdir:", false)]
    [DataRow("GITDIR:~/Work/", false)]
    [DataRow("onbranch:main", true)]
    [DataRow("onbranch:m*", true)]
    [DataRow("onbranch:*", true)]
    [DataRow("onbranch:MAIN", false)]
    [DataRow("onbranch:other", false)]
    [DataRow("onbranch:refs/heads/main", false)]
    [DataRow("onbranch:", false)]
    [DataRow("onbranch/i:MAIN", false)]
    [DataRow("hasconfig:remote.*.url:**", false)]
    [DataRow("nonsense:x", false)]
    [DataRow("", false)]
    public void Holds_Condition_AsInEza(string condition, bool expected) => Assert.AreEqual(expected, Holds(condition));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Holds_WindowsPatternStartingWithASlash_MatchesAtAnyDepth() => Assert.IsTrue(Holds("gitdir:/Work/"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Holds_UnixPatternStartingWithASlash_StartsAtTheRoot() => Assert.IsFalse(Holds("gitdir:/Work/"));

    [TestMethod]
    [DataRow("onbranch:feature/", true)]
    [DataRow("onbranch:feature/x/y", true)]
    [DataRow("onbranch:feature/**", true)]
    [DataRow("onbranch:**", true)]
    [DataRow("onbranch:feature/*", false)]
    [DataRow("onbranch:*", false)]
    public void Holds_BranchWithSlashes_AsInEza(string condition, bool expected)
    {
        WriteHead("ref: refs/heads/feature/x/y\n");

        Assert.AreEqual(expected, Holds(condition));
    }

    [TestMethod]
    [DataRow("0123456789012345678901234567890123456789\n")]
    [DataRow("ref: refs/remotes/o/main\n")]
    [DataRow(null)]
    public void Holds_HeadOnNoBranch_IsNotOnOne(string? head)
    {
        WriteHead(head);

        Assert.IsFalse(Holds("onbranch:**"));
    }

    [TestMethod]
    public void Holds_HeadThatCannotBeRead_IsNotOnABranch()
    {
        WriteHead(new string(' ', (1 << 20) + 1));

        Assert.IsFalse(Holds("onbranch:**"));
    }

    [TestMethod]
    public void Holds_OutsideARepository_IsFalse() =>
        Assert.IsFalse(new GitIncludeCondition(null, home).Holds("gitdir:**", ConfigurationFile));

    [TestMethod]
    public void Holds_HomeNotKnown_LeavesTheTildeAsItIs() =>
        Assert.IsFalse(new GitIncludeCondition(Location, null).Holds("gitdir:~/Work/", ConfigurationFile));

    [TestMethod]
    [DataRow("gitdir:")]
    [DataRow("onbranch:")]
    public void Holds_PatternLongerThanAnyPath_IsFalse(string kind) => Assert.IsFalse(Holds(kind + new string('*', 4097)));

    [TestMethod]
    public void Holds_GitDirectoryThatIsNotThere_IsMatchedAsNamed()
    {
        GitRepositoryLocation gone = Location with { GitDirectory = Path.Join(home, "gone") };

        Assert.IsTrue(new GitIncludeCondition(gone, home).Holds("gitdir:~/gone", ConfigurationFile));
    }

    private string ConfigurationFile => Path.Join(home, ".gitconfig");

    private bool Holds(string condition) =>
        new GitIncludeCondition(Location, home).Holds(condition.Replace("{home}", home.Replace('\\', '/'), StringComparison.Ordinal), ConfigurationFile);

    private void WriteHead(string? text)
    {
        string head = Path.Join(workTree, ".git", "HEAD");
        if (text is null)
        {
            File.Delete(head);
        }
        else
        {
            File.WriteAllText(head, text);
        }
    }
}
