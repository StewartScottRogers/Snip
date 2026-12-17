using Snip.Eza.Git.Repos;
using Snip.Eza.Git.UnitTests.Status;

namespace Snip.Eza.Git.UnitTests.Repos;

/// <summary>Each directory's --git-repos column, as measured from eza 0.23.5 -l --git-repos on repositories git built.</summary>
[TestClass]
public sealed class GitRepositorySummaryReaderTests
{
    [TestMethod]
    public void Read_NullDirectory_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => GitRepositorySummaryReader.Read(null!, null));

    [TestMethod]
    public void Read_CleanRepositoryOnMain_IsCleanWithAGreenBranch()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();

        GitRepositorySummary summary = GitRepositorySummaryReader.Read(repository.Root, null);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.MainOrMaster, "main"), summary);
        Assert.AreEqual("| main", summary.StateText + " " + summary.BranchText);
        Assert.AreEqual(summary, GitRepositorySummaryReader.Read(repository.Root + Path.DirectorySeparatorChar, null), "a trailing separator");
    }

    [TestMethod]
    public void Read_TheGitDirectoryItself_SummarisesItsRepository()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("n", "new\n").Open();

        GitRepositorySummary summary = GitRepositorySummaryReader.Read(Path.Join(repository.Root, ".git"), null);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Changed, GitRepositoryBranchKind.MainOrMaster, "main"), summary);
    }

    [TestMethod]
    public void Read_UntrackedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("d/n", "new\n").Open();

        Assert.AreEqual("+", GitRepositorySummaryReader.Read(repository.Root, null).StateText);
    }

    [TestMethod]
    public void Read_ModifiedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("f", "changed\n").Open();

        Assert.AreEqual("+", GitRepositorySummaryReader.Read(repository.Root, null).StateText);
    }

    [TestMethod]
    public void Read_StagedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("s", "s\n").Index("s", "s\n").Open();

        Assert.AreEqual("+", GitRepositorySummaryReader.Read(repository.Root, null).StateText);
    }

    [TestMethod]
    public void Read_DeletedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Tracked("g");
        File.Delete(Path.Join(repository.Root, "g"));
        repository.Open();

        Assert.AreEqual("+", GitRepositorySummaryReader.Read(repository.Root, null).StateText);
    }

    [TestMethod]
    public void Read_OnlyIgnoredUntrackedFiles_IsClean()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.log\n").Disk("x.log", "l\n").Open();

        Assert.AreEqual("|", GitRepositorySummaryReader.Read(repository.Root, null).StateText);
    }

    [TestMethod]
    [DataRow("master", GitRepositoryBranchKind.MainOrMaster)]
    [DataRow("topic", GitRepositoryBranchKind.Other)]
    [DataRow("develop", GitRepositoryBranchKind.Other)]
    [DataRow("feature/long-name", GitRepositoryBranchKind.Other)]
    public void Read_NamedBranch_GivesItsNameAndKind(string branch, GitRepositoryBranchKind kind)
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        MoveHeadTo(repository.Root, branch);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, kind, branch), GitRepositorySummaryReader.Read(repository.Root, null));
    }

    [TestMethod]
    public void Read_DetachedHead_ShowsHead()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        string commit = File.ReadAllText(Path.Join(repository.Root, ".git", "refs", "heads", "main"));
        File.WriteAllText(Path.Join(repository.Root, ".git", "HEAD"), commit);

        GitRepositorySummary summary = GitRepositorySummaryReader.Read(repository.Root, null);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.Detached, null), summary);
        Assert.AreEqual("| HEAD", summary.StateText + " " + summary.BranchText);
    }

    [TestMethod]
    public void Read_UnbornBranch_ShowsADash()
    {
        using StatusRepository repository = new();
        repository.Open();
        Directory.CreateDirectory(Path.Join(repository.Root, ".git", "refs"));

        GitRepositorySummary summary = GitRepositorySummaryReader.Read(repository.Root, null);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.None, null), summary);
        Assert.AreEqual("| -", summary.StateText + " " + summary.BranchText);
    }

    [TestMethod]
    public void Read_UnbornBranchWithAFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Disk("f", "a\n").Open();
        Directory.CreateDirectory(Path.Join(repository.Root, ".git", "refs"));

        Assert.AreEqual("+ -", Columns(GitRepositorySummaryReader.Read(repository.Root, null)));
    }

    [TestMethod]
    public void Read_FolderInsideAWorkingTree_IsNotARepository()
    {
        using StatusRepository repository = new();
        repository.Tracked("sub/q").Open();

        Assert.AreSame(GitRepositorySummary.NotRepository, GitRepositorySummaryReader.Read(Path.Join(repository.Root, "sub"), null));
        Assert.AreSame(GitRepositorySummary.NotRepository, GitRepositorySummaryReader.Read(Path.Join(repository.Root, ".git", "objects"), null));
    }

    [TestMethod]
    [DataRow("HEAD")]
    [DataRow("objects")]
    [DataRow("refs")]
    public void Read_GitDirectoryMissingAPart_IsNotARepository(string missing)
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        string part = Path.Join(repository.Root, ".git", missing);
        if (File.Exists(part))
        {
            File.Delete(part);
        }
        else
        {
            Directory.Delete(part, recursive: true);
        }

        Assert.AreSame(GitRepositorySummary.NotRepository, GitRepositorySummaryReader.Read(repository.Root, null));
    }

    [TestMethod]
    public void Read_OutsideAnyRepositoryOrWithAJunkGitFile_IsNotARepository()
    {
        string root = Path.Combine(Path.GetTempPath(), "snip-eza-repos-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Join(root, "plain"));
            Directory.CreateDirectory(Path.Join(root, "junk"));
            File.WriteAllText(Path.Join(root, "junk", ".git"), "junk\n");
            Directory.CreateDirectory(Path.Join(root, "empty", ".git"));
            Directory.CreateDirectory(Path.Join(root, "bare.git", "objects"));
            Directory.CreateDirectory(Path.Join(root, "bare.git", "refs"));
            File.WriteAllText(Path.Join(root, "bare.git", "HEAD"), "ref: refs/heads/main\n");

            foreach (string name in new[] { "plain", "junk", "empty", "bare.git" })
            {
                Assert.AreSame(GitRepositorySummary.NotRepository, GitRepositorySummaryReader.Read(Path.Join(root, name), null), name);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void Read_GitFileNamingAnotherGitDirectory_IsARepositoryWithThatIndex()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        string linked = Path.Join(repository.Root, "linked");
        Directory.CreateDirectory(linked);
        File.WriteAllText(Path.Join(linked, ".git"), "gitdir: ../.git\n");

        Assert.AreEqual("+ main", Columns(GitRepositorySummaryReader.Read(linked, null)), "f is missing from the linked working tree");
    }

    private static string Columns(GitRepositorySummary summary) => summary.StateText + " " + summary.BranchText;

    private static void MoveHeadTo(string root, string branch)
    {
        string gitDirectory = Path.Join(root, ".git");
        string commit = File.ReadAllText(Path.Join(gitDirectory, "refs", "heads", "main"));
        string reference = Path.Join(gitDirectory, "refs", "heads", branch);
        Directory.CreateDirectory(Path.GetDirectoryName(reference)!);
        File.WriteAllText(reference, commit);
        File.WriteAllText(Path.Join(gitDirectory, "HEAD"), "ref: refs/heads/" + branch + "\n");
    }
}
