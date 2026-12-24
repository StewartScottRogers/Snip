using System.Text;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitTreeFlattenerTests
{
    private const string SubmoduleCommitId = "3333333333333333333333333333333333333333";

    [TestMethod]
    public void FlattenHead_NestedTree_ListsEveryFileByPath()
    {
        using TemporaryGitRepository repository = new();
        string readme = repository.WriteLoose(GitObjectType.Blob, "hello\n"u8.ToArray());
        string script = repository.WriteLoose(GitObjectType.Blob, "#!/bin/sh\n"u8.ToArray());
        string inner = repository.WriteLoose(GitObjectType.Tree, TemporaryGitRepository.TreeEntry("100755", "run.sh", script));
        string outer = repository.WriteLoose(GitObjectType.Tree, TemporaryGitRepository.TreeEntry("40000", "deep", inner));
        string root = repository.WriteLoose(GitObjectType.Tree, [
            .. TemporaryGitRepository.TreeEntry("100644", "README", readme),
            .. TemporaryGitRepository.TreeEntry("40000", "src", outer),
            .. TemporaryGitRepository.TreeEntry("120000", "link", readme),
            .. TemporaryGitRepository.TreeEntry("160000", "sub", SubmoduleCommitId)]);
        string commit = repository.WriteLoose(GitObjectType.Commit, Encoding.ASCII.GetBytes($"tree {root}\n\nmessage\n"));
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        repository.WriteGitFile(Path.Combine("refs", "heads", "main"), commit + "\n");

        IReadOnlyDictionary<string, GitTreeFile> files = GitTreeFlattener.FlattenHead(repository.Location);

        Assert.HasCount(4, files);
        Assert.AreEqual(new GitTreeFile(0x81a4, readme), files["README"]);
        Assert.AreEqual(new GitTreeFile(0x81ed, script), files["src/deep/run.sh"]);
        Assert.AreEqual(new GitTreeFile(0xa000, readme), files["link"]);
        Assert.AreEqual(new GitTreeFile(0xe000, SubmoduleCommitId), files["sub"]);
    }

    [TestMethod]
    public void FlattenHead_UnbornBranch_IsEmpty()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");

        IReadOnlyDictionary<string, GitTreeFile> files = GitTreeFlattener.FlattenHead(repository.Location);

        Assert.IsEmpty(files);
    }

    [TestMethod]
    public void Flatten_EmptyTree_IsEmpty()
    {
        using TemporaryGitRepository repository = new();
        string tree = repository.WriteLoose(GitObjectType.Tree, []);

        IReadOnlyDictionary<string, GitTreeFile> files = GitTreeFlattener.Flatten(GitObjectDatabase.Open(repository.Location), tree);

        Assert.IsEmpty(files);
    }

    [TestMethod]
    public void FlattenHead_CommitOrItsTreeMissing_IsEmptyAsInEza()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteGitFile("HEAD", SubmoduleCommitId + "\n");
        Assert.IsEmpty(GitTreeFlattener.FlattenHead(repository.Location));

        string commit = repository.WriteLoose(GitObjectType.Commit, Encoding.ASCII.GetBytes($"tree {SubmoduleCommitId}\n\nmessage\n"));
        repository.WriteGitFile("HEAD", commit + "\n");
        Assert.IsEmpty(GitTreeFlattener.FlattenHead(repository.Location));
    }

    [TestMethod]
    public void Flatten_SubtreeMissing_Throws()
    {
        using TemporaryGitRepository repository = new();
        string root = repository.WriteLoose(GitObjectType.Tree, TemporaryGitRepository.TreeEntry("40000", "d", SubmoduleCommitId));

        Assert.ThrowsExactly<InvalidDataException>(() => GitTreeFlattener.Flatten(GitObjectDatabase.Open(repository.Location), root));
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void Flatten_FewObjectsStandingForMoreEntriesThanARepositoryHas_Throws()
    {
        using TemporaryGitRepository repository = new();
        string tree = repository.WriteLoose(GitObjectType.Tree, []);
        for (int level = 0; level < 12; level++)
        {
            tree = repository.WriteLoose(GitObjectType.Tree, [.. Enumerable.Range(0, 10).SelectMany(name => TemporaryGitRepository.TreeEntry("40000", $"{name}", tree))]);
        }

        Assert.ThrowsExactly<InvalidDataException>(() => GitTreeFlattener.Flatten(GitObjectDatabase.Open(repository.Location), tree));
    }

    [TestMethod]
    public void Flatten_DeeperOrLongerThanAnyPathOnDisk_Throws()
    {
        using TemporaryGitRepository repository = new();
        string deep = repository.WriteLoose(GitObjectType.Tree, []);
        for (int level = 0; level < 300; level++)
        {
            deep = repository.WriteLoose(GitObjectType.Tree, TemporaryGitRepository.TreeEntry("40000", "d", deep));
        }

        string wide = repository.WriteLoose(GitObjectType.Tree, TemporaryGitRepository.TreeEntry("100644", new string('n', 5000), SubmoduleCommitId));

        Assert.ThrowsExactly<InvalidDataException>(() => GitTreeFlattener.Flatten(GitObjectDatabase.Open(repository.Location), deep));
        Assert.ThrowsExactly<InvalidDataException>(() => GitTreeFlattener.Flatten(GitObjectDatabase.Open(repository.Location), wide));
    }
}
