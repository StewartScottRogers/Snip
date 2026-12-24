using Snip.Eza.Git.Status;

namespace Snip.Eza.Git.UnitTests.Status;

/// <summary>Each file's two columns, as measured from eza 0.23.5 -l --git on repositories git built.</summary>
[TestClass]
public sealed class GitRepositoryStatusFileTests
{
    [TestMethod]
    public void StatusOf_WorkingTreeChanges_MatchEza()
    {
        using StatusRepository repository = new();
        repository.Tracked("clean.txt").Tracked("modified.txt").Disk("modified.txt", "changed\n")
            .Tracked("gone.txt").Disk("untracked.txt", "new\n")
            .Disk("touched.txt", "same\n").Head("touched.txt", "same\n").Index("touched.txt", "same\n", staleStat: true);
        File.Delete(Path.Join(repository.Root, "gone.txt"));
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "clean.txt"));
        Assert.AreEqual("-M", repository.Text(status, "modified.txt"));
        Assert.AreEqual("-D", repository.Text(status, "gone.txt"));
        Assert.AreEqual("-N", repository.Text(status, "untracked.txt"));
        Assert.AreEqual("--", repository.Text(status, "touched.txt"));
        Assert.AreEqual(repository.Root, status.WorkTreeDirectory);
    }

    [TestMethod]
    public void StatusOf_StagedChanges_MatchEza()
    {
        using StatusRepository repository = new();
        repository.Disk("added.txt", "a\n").Index("added.txt", "a\n")
            .Head("twice.txt", "one\n").Index("twice.txt", "two\n").Disk("twice.txt", "three\n")
            .Head("removed.txt", "r\n").Disk("removed.txt", "r\n")
            .Head("old.txt", "moved\n").Index("new.txt", "moved\n").Disk("new.txt", "moved\n")
            .Head("run.sh", "x\n", "100755").Index("run.sh", "x\n").Disk("run.sh", "x\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("N-", repository.Text(status, "added.txt"));
        Assert.AreEqual("MM", repository.Text(status, "twice.txt"));
        Assert.AreEqual("DN", repository.Text(status, "removed.txt"));
        Assert.AreEqual("N-", repository.Text(status, "new.txt"), "renames are not detected");
        Assert.AreEqual("M-", repository.Text(status, "run.sh"));
    }

    [TestMethod]
    public void StatusOf_IgnoredFilesAndTheGitFolder_AreIgnored()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.log\n").Disk("debug.log", "x\n").Disk("keep.txt", "x\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-I", repository.Text(status, "debug.log"));
        Assert.AreEqual("-I", repository.Text(status, ".git", isDirectory: true));
        Assert.IsTrue(status.IsIgnored(Path.Join(repository.Root, "debug.log"), isDirectory: false));
        Assert.IsFalse(status.IsIgnored(Path.Join(repository.Root, "keep.txt"), isDirectory: false));
    }

    [TestMethod]
    public void StatusOf_ConflictedPath_IsUnmergedInTheUnstagedColumn()
    {
        using StatusRepository repository = new();
        repository.Head("both.txt", "base\n").Disk("both.txt", "<<<<<<<\n")
            .Index("both.txt", "base\n", stage: 1).Index("both.txt", "ours\n", stage: 2).Index("both.txt", "theirs\n", stage: 3);
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-U", repository.Text(status, "both.txt"));
    }

    [TestMethod]
    public void StatusOf_TypeChanges_MatchEza()
    {
        using StatusRepository repository = new();
        repository.Head("was-link", "target", "120000").Index("was-link", "target", "120000").Disk("was-link", "regular\n")
            .Head("checked-out-link", "target", "120000").Index("checked-out-link", "target", "120000").Disk("checked-out-link", "target")
            .Head("staged", "target", "120000").Index("staged", "regular\n").Disk("staged", "regular\n")
            .GitFile("config", "[core]\n\tsymlinks = false\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-T", repository.Text(status, "was-link"));
        Assert.AreEqual("--", repository.Text(status, "checked-out-link"), "core.symlinks false checks a link out as a file holding its target");
        Assert.AreEqual("T-", repository.Text(status, "staged"));
    }

    [TestMethod]
    public void StatusOf_SymbolicLinksOnDisk_CompareTheirTargets()
    {
        using StatusRepository repository = new();
        repository.Disk("target", "t\n").Tracked("now-link")
            .Head("same", "target", "120000").Index("same", "target", "120000")
            .Head("retargeted", "elsewhere", "120000").Index("retargeted", "elsewhere", "120000");
        File.Delete(Path.Join(repository.Root, "now-link"));
        foreach (string link in new[] { "now-link", "same", "retargeted" })
        {
            File.CreateSymbolicLink(Path.Join(repository.Root, link), "target");
        }

        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("-T", repository.Text(status, "now-link"));
        Assert.AreEqual("--", repository.Text(status, "same"));
        Assert.AreEqual("-M", repository.Text(status, "retargeted"));
    }

    [TestMethod]
    public void StatusOf_Submodule_IsCleanWhileItsDirectoryExists()
    {
        using StatusRepository repository = new();
        repository.Head("sub", "commit", "160000").Index("sub", "commit", "160000").Disk("sub/inside.txt", "x\n")
            .Head("lost/sub", "commit", "160000").Index("lost/sub", "commit", "160000").Disk("lost/keep.txt", "k\n").Index("lost/keep.txt", "k\n").Head("lost/keep.txt", "k\n");
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", repository.Text(status, "sub", isDirectory: true));
        Assert.AreEqual("-D", repository.Text(status, "lost", isDirectory: true));
    }

    [TestMethod]
    public void StatusOf_CommitOfHeadMissing_HasEveryIndexedFileAdded()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        repository.GitFile("refs/heads/main", new string('1', 40) + "\n");

        Assert.AreEqual("N-", repository.Text(GitRepositoryStatus.Open(repository.Repository.Location, repository.UserFiles), "f"));
    }

    [TestMethod]
    public void StatusOf_PathsOutsideTheWorkingTree_AreUnmodified()
    {
        using StatusRepository repository = new();
        GitRepositoryStatus status = repository.Open();

        Assert.AreEqual("--", status.StatusOf(Path.GetDirectoryName(repository.Root)!, isDirectory: true).Text);
        Assert.AreEqual("--", status.StatusOf(Path.Join(repository.Root, "..", "elsewhere.txt"), isDirectory: false).Text);
        Assert.AreEqual("--", status.StatusOf(@"\\server\share\file.txt", isDirectory: false).Text);
    }
}
