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
}
