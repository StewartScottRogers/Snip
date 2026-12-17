using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

/// <summary>Expected ids were measured with git hash-object.</summary>
[TestClass]
public sealed class GitObjectHasherTests
{
    [TestMethod]
    public void HashBlob_HelloLine_MatchesGit()
    {
        string id = GitObjectHasher.HashBlob("hello\n"u8);

        Assert.AreEqual("ce013625030ba8dba906f756967f9e9ca394464a", id);
    }

    [TestMethod]
    public void HashBlob_Empty_MatchesGit()
    {
        string id = GitObjectHasher.HashBlob([]);

        Assert.AreEqual("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", id);
    }

    [TestMethod]
    public void Hash_EmptyTree_MatchesGit()
    {
        string id = GitObjectHasher.Hash(GitObjectType.Tree, []);

        Assert.AreEqual("4b825dc642cb6eb9a060e54bf8d69288fbee4904", id);
    }

    [TestMethod]
    public void HashFile_FileHoldingHelloLine_MatchesGit()
    {
        using TemporaryGitRepository repository = new();
        repository.WriteFile("hello.txt", "hello\n");

        string id = GitObjectHasher.HashFile(Path.Combine(repository.Root, "hello.txt"));

        Assert.AreEqual("ce013625030ba8dba906f756967f9e9ca394464a", id);
    }
}
