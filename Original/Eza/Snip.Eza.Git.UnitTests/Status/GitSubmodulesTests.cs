using Snip.Eza.Git.UnitTests.Status;

namespace Snip.Eza.Git.Status;

/// <summary>A submodule's unstaged column, as measured from eza 0.23.5 -l --git on repositories git built.</summary>
[TestClass]
public sealed class GitSubmodulesTests
{
    [TestMethod]
    public void StatusOf_SubmoduleAtTheRecordedCommit_IsUnmodifiedWithNothingBelowIt()
    {
        using StatusRepository outer = new();
        using StatusRepository inner = Inner();

        Assert.AreEqual("--", Status(outer, inner));
        Assert.AreEqual("--", outer.Text(outer.Open(), "sub/f"));
        Assert.AreEqual("--", outer.Open().StatusOfLinkedDirectory(Path.Join(outer.Root, "sub")).Text);
    }

    [TestMethod]
    [DataRow("content", "none", "-M")]
    [DataRow("content", "untracked", "-M")]
    [DataRow("content", "dirty", "--")]
    [DataRow("content", "all", "--")]
    [DataRow("untracked", "none", "-M")]
    [DataRow("untracked", "untracked", "--")]
    [DataRow("commit", "none", "-M")]
    [DataRow("commit", "dirty", "-M")]
    [DataRow("commit", "all", "--")]
    [DataRow("junk HEAD", "none", "-M")]
    [DataRow("junk configuration", "none", "-M")]
    [DataRow("junk index", "none", "--")]
    [DataRow("no objects", "none", "--")]
    public void StatusOf_ChangedSubmodule_FollowsItsIgnoreSetting(string change, string ignore, string expected)
    {
        using StatusRepository outer = new();
        using StatusRepository inner = Inner();
        string commit = Commit(inner);
        switch (change)
        {
            case "content":
                inner.Disk("f", "changed\n");
                break;
            case "untracked":
                inner.Disk("n", "new\n");
                break;
            case "commit":
                commit = new string('1', 40);
                break;
            case "junk HEAD":
                inner.GitFile("HEAD", "junk\n");
                break;
            case "junk configuration":
                inner.GitFile("config", "[junk\n");
                break;
            case "junk index":
                inner.GitFile("index", "junk");
                break;
            default:
                Directory.Delete(inner.Repository.ObjectsDirectory, recursive: true);
                Directory.CreateDirectory(inner.Repository.ObjectsDirectory);
                break;
        }

        outer.Disk(".gitmodules", $"[submodule \"sub\"]\n\tignore = {ignore}\n");

        Assert.AreEqual(expected, Status(outer, inner, commit));
    }

    [TestMethod]
    [DataRow("[submodule \"sub\"]\n\tignore = junk\n")]
    [DataRow("[junk\n")]
    public void Open_MalformedGitmodules_ThrowsOnlyWithASubmodule(string content)
    {
        using StatusRepository outer = new();
        using StatusRepository inner = Inner();
        outer.Tracked("t").Disk(".gitmodules", content);

        Assert.AreEqual("--", outer.Text(outer.Open(), "t"));
        Assert.ThrowsExactly<InvalidDataException>(() => Status(outer, inner));
    }

    [TestMethod]
    public void StatusOf_SubmoduleThatIsGoneOrAFile_IsDeletedOrOfAnotherType()
    {
        using StatusRepository repository = new();
        repository.Submodule("gone", new string('1', 40)).Submodule("file", new string('1', 40)).Disk("file", "x\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-D", repository.Text(status, "gone"));
        Assert.AreEqual("-T", repository.Text(status, "file"));
    }

    [TestMethod]
    public void StatusOf_SubmoduleOnlyInHead_IsAnUntrackedRepository()
    {
        using StatusRepository outer = new();
        using StatusRepository inner = Inner();
        outer.Head("sub", "x", "160000").Disk("sub/.git", GitFileOf(inner)).Disk("sub/f", "base\n");
        GitRepositoryStatus status = outer.Open();

        Assert.AreEqual("DN", outer.Text(status, "sub", isDirectory: true));
        Assert.AreEqual("--", outer.Text(status, "sub/f"));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void Open_SubmoduleThatIsTheRepositoryItself_Ends()
    {
        using StatusRepository repository = new();
        repository.Tracked("t").Open();
        string commit = Commit(repository);
        repository.Submodule("sub", commit).Disk("sub/.git", "gitdir: ../.git\n").GitFile("config", "[core]\n\tworktree = ..\n");

        Assert.AreEqual("--", repository.Text(repository.Open(), "t"));
    }

    private static StatusRepository Inner()
    {
        StatusRepository inner = new();
        inner.Tracked("f").Open();
        return inner;
    }

    private static string Commit(StatusRepository repository) => File.ReadAllText(Path.Join(repository.Repository.GitDirectory, "refs", "heads", "main")).Trim();

    private static string GitFileOf(StatusRepository inner) => "gitdir: " + inner.Repository.GitDirectory + "\n";

    // The submodule's working tree is the inner repository's own, through core.worktree as git writes it.
    private static string Status(StatusRepository outer, StatusRepository inner, string? commit = null)
    {
        string configuration = Path.Join(inner.Repository.GitDirectory, "config");
        if (!File.Exists(configuration))
        {
            inner.GitFile("config", $"[core]\n\tworktree = {inner.Root.Replace('\\', '/')}\n");
        }

        outer.Submodule("sub", commit ?? Commit(inner)).Disk("sub/.git", GitFileOf(inner)).Disk("sub/f", "base\n");
        return outer.Text(outer.Open(), "sub", isDirectory: true);
    }
}
