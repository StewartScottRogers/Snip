using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Repos;
using Snip.Eza.Git.UnitTests.Status;

namespace Snip.Eza.Git.UnitTests.Repos;

/// <summary>Each directory's --git-repos column, as measured from eza 0.23.5 -l --git-repos on repositories git built.</summary>
[TestClass]
public sealed class GitRepositorySummaryReaderTests
{
    [TestMethod]
    public void Locate_NullDirectory_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => GitRepositorySummaryReader.Locate(null!));

    [TestMethod]
    public void Read_CleanRepositoryOnMain_IsCleanWithAGreenBranch()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();

        GitRepositorySummary summary = Summary(repository.Root);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.MainOrMaster, "main"), summary);
        Assert.AreEqual("| main", summary.StateText + " " + summary.BranchText);
        Assert.AreEqual(summary, Summary(repository.Root + Path.DirectorySeparatorChar), "a trailing separator");
    }

    [TestMethod]
    public void Read_TheGitDirectoryItself_SummarisesItsRepository()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("n", "new\n").Open();

        GitRepositorySummary summary = Summary(Path.Join(repository.Root, ".git"));

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Changed, GitRepositoryBranchKind.MainOrMaster, "main"), summary);
    }

    [TestMethod]
    public void Read_UntrackedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("d/n", "new\n").Open();

        Assert.AreEqual("+", Summary(repository.Root).StateText);
    }

    [TestMethod]
    public void Read_ModifiedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("f", "changed\n").Open();

        Assert.AreEqual("+", Summary(repository.Root).StateText);
    }

    [TestMethod]
    public void Read_StagedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Disk("s", "s\n").Index("s", "s\n").Open();

        Assert.AreEqual("+", Summary(repository.Root).StateText);
    }

    [TestMethod]
    public void Read_DeletedFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Tracked("g");
        File.Delete(Path.Join(repository.Root, "g"));
        repository.Open();

        Assert.AreEqual("+", Summary(repository.Root).StateText);
    }

    [TestMethod]
    public void Read_OnlyIgnoredUntrackedFiles_IsClean()
    {
        using StatusRepository repository = new();
        repository.Tracked(".gitignore", "*.log\n").Disk("x.log", "l\n").Open();

        Assert.AreEqual("|", Summary(repository.Root).StateText);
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

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, kind, branch), Summary(repository.Root));
    }

    [TestMethod]
    public void Read_DetachedHead_ShowsHead()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        string commit = File.ReadAllText(Path.Join(repository.Root, ".git", "refs", "heads", "main"));
        File.WriteAllText(Path.Join(repository.Root, ".git", "HEAD"), commit);

        GitRepositorySummary summary = Summary(repository.Root);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.Detached, null), summary);
        Assert.AreEqual("| HEAD", summary.StateText + " " + summary.BranchText);
    }

    [TestMethod]
    public void Read_UnbornBranch_ShowsADash()
    {
        using StatusRepository repository = new();
        repository.Open();
        Directory.CreateDirectory(Path.Join(repository.Root, ".git", "refs"));

        GitRepositorySummary summary = Summary(repository.Root);

        Assert.AreEqual(new GitRepositorySummary(GitRepositoryState.Clean, GitRepositoryBranchKind.None, null), summary);
        Assert.AreEqual("| -", summary.StateText + " " + summary.BranchText);
    }

    [TestMethod]
    public void Read_UnbornBranchWithAFile_IsChanged()
    {
        using StatusRepository repository = new();
        repository.Disk("f", "a\n").Open();
        Directory.CreateDirectory(Path.Join(repository.Root, ".git", "refs"));

        Assert.AreEqual("+ -", Columns(Summary(repository.Root)));
    }

    [TestMethod]
    public void Read_FolderInsideAWorkingTree_IsNotARepository()
    {
        using StatusRepository repository = new();
        repository.Tracked("sub/q").Open();

        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(Path.Join(repository.Root, "sub")));
        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(Path.Join(repository.Root, ".git", "objects")));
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

        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(repository.Root));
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
                Assert.AreSame(GitRepositorySummary.NotRepository, Summary(Path.Join(root, name)), name);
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

        Assert.AreEqual("+ main", Columns(Summary(linked)), "f is missing from the linked working tree");
    }

    [TestMethod]
    public void Read_CommitOrRootTreeMissing_IsChangedWithItsBranch()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        repository.GitFile("refs/heads/main", new string('1', 40) + "\n");

        Assert.AreEqual("+ main", Columns(Summary(repository.Root)));
    }

    [TestMethod]
    public void ReadBranchAlone_BrokenIndex_StillGivesTheBranchThatReadDoesNot()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        repository.GitFile("index", "junk");

        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(repository.Root));
        Assert.AreEqual("main", BranchAlone(repository.Root).BranchText);
    }

    [TestMethod]
    public void ReadBranchAlone_BrokenHeadOrConfiguration_IsNotARepository()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        repository.GitFile("HEAD", "ref: refs/heads/../main\n");
        Assert.AreSame(GitRepositorySummary.NotRepository, BranchAlone(repository.Root));

        repository.GitFile("HEAD", "ref: refs/heads/main\n").GitFile("config", "[junk\n");
        Assert.AreSame(GitRepositorySummary.NotRepository, BranchAlone(repository.Root));
        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(repository.Root));
    }

    [TestMethod]
    public void Read_BareRepositoryByItsConfiguration_HasOnlyABranch()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").GitFile("config", "[core]\n\tbare = true\n").Open();

        Assert.AreSame(GitRepositorySummary.NotRepository, Summary(repository.Root));
        Assert.AreEqual("main", BranchAlone(repository.Root).BranchText);
    }

    [TestMethod]
    public void ReadBranchAlone_BranchLeadingToABlobOrABrokenCommit_IsADashOrTheBranch()
    {
        using StatusRepository repository = new();
        repository.Tracked("f").Open();
        string blob = repository.Repository.WriteLoose(GitObjectType.Blob, "x"u8.ToArray());
        repository.GitFile("refs/heads/main", blob + "\n");
        Assert.AreEqual("-", BranchAlone(repository.Root).BranchText);

        string broken = new('2', 40);
        repository.Repository.WriteLooseRaw(broken, "commit 3\0abc"u8.ToArray());
        repository.GitFile("refs/heads/main", broken + "\n");
        Assert.AreEqual("main", BranchAlone(repository.Root).BranchText);
    }

    private static GitRepositorySummary Summary(string directory) =>
        GitRepositorySummaryReader.Locate(directory) is { } location ? GitRepositorySummaryReader.Read(location, GitUserFiles.None) : GitRepositorySummary.NotRepository;

    private static GitRepositorySummary BranchAlone(string directory) =>
        GitRepositorySummaryReader.ReadBranchAlone(GitRepositorySummaryReader.Locate(directory)!, GitUserFiles.None);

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
