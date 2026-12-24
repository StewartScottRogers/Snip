using System.Text;
using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitObjectParserTests
{
    private const string TreeId = "4b825dc642cb6eb9a060e54bf8d69288fbee4904";
    private const string BlobId = "ce013625030ba8dba906f756967f9e9ca394464a";

    [TestMethod]
    public void ReadCommitTreeId_Commit_ReturnsTheTreeLine()
    {
        byte[] commit = Encoding.ASCII.GetBytes($"tree {TreeId}\nauthor A <a@example.com> 0 +0000\n\nmessage\n");

        string id = GitObjectParser.ReadCommitTreeId(commit);

        Assert.AreEqual(TreeId, id);
    }

    [TestMethod]
    [DataRow("tree 4b82")]
    [DataRow("parent 4b825dc642cb6eb9a060e54bf8d69288fbee4904\n")]
    public void ReadCommitTreeId_NoTreeLine_Throws(string commit)
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectParser.ReadCommitTreeId(Encoding.ASCII.GetBytes(commit)));
    }

    [TestMethod]
    public void ParseTree_TwoEntries_ReturnsModeNameAndId()
    {
        byte[] tree = [.. TemporaryGitRepository.TreeEntry("100644", "a é.txt", BlobId), .. TemporaryGitRepository.TreeEntry("40000", "dir", TreeId)];

        IReadOnlyList<GitTreeEntry> entries = GitObjectParser.ParseTree(tree);

        CollectionAssert.AreEqual(new[] { new GitTreeEntry(0x81a4, "a é.txt", BlobId), new GitTreeEntry(0x4000, "dir", TreeId) }, entries.ToArray());
    }

    [TestMethod]
    [DataRow("100644 name")]
    [DataRow("100644name\0aaaaaaaaaaaaaaaaaaaa")]
    [DataRow("100644 name\0short")]
    [DataRow(" name\0aaaaaaaaaaaaaaaaaaaa")]
    [DataRow("1006449 name\0aaaaaaaaaaaaaaaaaaaa")]
    [DataRow("-1 name\0aaaaaaaaaaaaaaaaaaaa")]
    [DataRow("99999 name\0aaaaaaaaaaaaaaaaaaaa")]
    public void ParseTree_EntryCutShortOrWithoutAMode_Throws(string tree)
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectParser.ParseTree(Encoding.ASCII.GetBytes(tree)));
    }
}
