using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitReferenceReaderTests
{
    private const string CommitId = "1111111111111111111111111111111111111111";
    private const string OtherId = "2222222222222222222222222222222222222222";

    [TestMethod]
    public void ReadHead_BranchWithLooseRef_ReturnsBranchAndCommit()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/feature/x\n");
        repository.WriteGitFile(Path.Combine("refs", "heads", "feature", "x"), CommitId + "\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.AreEqual(new GitHead("feature/x", CommitId), head);
    }

    [TestMethod]
    public void ReadHead_BranchOnlyInPackedRefs_ReturnsItsCommit()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("packed-refs", $"# pack-refs with: peeled fully-peeled sorted \n{OtherId} refs/heads/other\n{CommitId} refs/heads/main\n^{OtherId}\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.AreEqual(new GitHead("main", CommitId), head);
    }

    [TestMethod]
    public void ReadHead_BranchWithNoRef_IsUnborn()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("packed-refs", $"{OtherId} refs/heads/other\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.IsTrue(head.IsUnborn);
        Assert.AreEqual("main", head.BranchName);
    }

    [TestMethod]
    public void ReadHead_CommitId_IsDetached()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", CommitId + "\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.AreEqual(new GitHead(null, CommitId), head);
    }

    [TestMethod]
    public void ReadHead_RefOutsideRefsHeads_KeepsTheFullName()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/remotes/origin/main\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.AreEqual(new GitHead("refs/remotes/origin/main", null), head);
    }

    [TestMethod]
    public void Resolve_RefInCommonDirectory_IsFoundFromALinkedWorktree()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile(Path.Combine("refs", "heads", "main"), "ref: refs/heads/next\n");
        repository.WriteGitFile(Path.Combine("refs", "heads", "next"), CommitId + "\n");
        GitRepositoryLocation linked = new(repository.Root, Path.Combine(repository.GitDirectory, "worktrees", "linked"), repository.GitDirectory);

        string? id = GitReferenceReader.Resolve(linked, "refs/heads/main");

        Assert.AreEqual(CommitId, id);
    }

    [TestMethod]
    public void Resolve_SymbolicLoop_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile(Path.Combine("refs", "heads", "a"), "ref: refs/heads/b\n");
        repository.WriteGitFile(Path.Combine("refs", "heads", "b"), "ref: refs/heads/a\n");

        Assert.ThrowsExactly<InvalidDataException>(() => GitReferenceReader.Resolve(repository.Location, "refs/heads/a"));
    }
}
