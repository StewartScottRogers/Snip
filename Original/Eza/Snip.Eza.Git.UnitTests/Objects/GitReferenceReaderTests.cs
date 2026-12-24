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
    public void ReadHead_RefOutsideRefsHeads_IsNamedWithoutItsPrefix()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/remotes/origin/main\n");

        GitHead head = GitReferenceReader.ReadHead(repository.Location);

        Assert.AreEqual(new GitHead("origin/main", null), head);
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

    [TestMethod]
    public void ReadHead_ChainOfSymbolicRefs_IsNamedByTheLast()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/s1\n");
        for (int number = 1; number < 6; number++)
        {
            repository.WriteGitFile($"refs/heads/s{number}", $"ref: refs/heads/s{number + 1}\n");
        }

        repository.WriteGitFile("refs/heads/s6", CommitId + "\n");
        Assert.AreEqual(new GitHead("s6", CommitId), GitReferenceReader.ReadHead(repository.Location));

        repository.WriteGitFile("refs/heads/s6", "ref: refs/heads/s7\n");
        repository.WriteGitFile("refs/heads/s7", CommitId + "\n");
        Assert.ThrowsExactly<InvalidDataException>(() => GitReferenceReader.ReadHead(repository.Location), "one more than eza follows");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("junk\n")]
    [DataRow("ref:refs/heads/main\n")]
    [DataRow("ref:  refs/heads/main\n")]
    [DataRow("ref: ../../outside\n")]
    [DataRow("ref: refs/heads/../../../outside\n")]
    [DataRow("ref: refs/heads/a b\n")]
    [DataRow("ref: refs/heads/a\nmore\n")]
    [DataRow("ref: refs//main\n")]
    [DataRow("ref: refs/heads/.a\n")]
    [DataRow("ref: refs/heads/a.\n")]
    [DataRow("ref: refs/heads/a.lock\n")]
    [DataRow("ref: refs/heads/a@{1}\n")]
    [DataRow("111111111111111111111111111111111111111\n")]
    [DataRow("11111111111111111111111111111111111111111\n")]
    [DataRow("g111111111111111111111111111111111111111\n")]
    public void ReadHead_Malformed_Throws(string head)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", head);

        Assert.ThrowsExactly<InvalidDataException>(() => GitReferenceReader.ReadHead(repository.Location));
    }

    [TestMethod]
    public void ReadHead_Missing_Throws()
    {
        using TemporaryGitRepository repository = new();

        Assert.ThrowsExactly<InvalidDataException>(() => GitReferenceReader.ReadHead(repository.Location));
    }

    [TestMethod]
    [DataRow("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [DataRow("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa and more\n")]
    public void ReadHead_IdInCapitalsOrFollowedByText_IsRead(string head)
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", head);

        Assert.AreEqual(new GitHead(null, new string('a', 40)), GitReferenceReader.ReadHead(repository.Location));
    }

    [TestMethod]
    public void ReadHead_RefThatIsADirectory_IsUnborn()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("refs/heads/main/x", CommitId + "\n");
        repository.WriteGitFile("packed-refs", "\n");

        Assert.AreEqual(new GitHead("main", null), GitReferenceReader.ReadHead(repository.Location));
    }

    [TestMethod]
    public void ReadHead_MalformedPackedRefs_Throws()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile("packed-refs", "junk\n");

        Assert.ThrowsExactly<InvalidDataException>(() => GitReferenceReader.ReadHead(repository.Location));
    }
}
