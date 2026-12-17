using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitObjectTypeNamesTests
{
    [TestMethod]
    [DataRow(GitObjectType.Commit, "commit")]
    [DataRow(GitObjectType.Tree, "tree")]
    [DataRow(GitObjectType.Blob, "blob")]
    [DataRow(GitObjectType.Tag, "tag")]
    public void ToNameAndFromName_EachType_RoundTrip(GitObjectType type, string name)
    {
        string written = GitObjectTypeNames.ToName(type);
        GitObjectType read = GitObjectTypeNames.FromName(name);

        Assert.AreEqual(name, written);
        Assert.AreEqual(type, read);
    }

    [TestMethod]
    public void ToName_UnknownType_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GitObjectTypeNames.ToName((GitObjectType)9));
    }

    [TestMethod]
    public void FromName_UnknownName_Throws()
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectTypeNames.FromName("note"));
    }

    [TestMethod]
    public void FromPackNumber_Three_IsBlob()
    {
        GitObjectType type = GitObjectTypeNames.FromPackNumber(3);

        Assert.AreEqual(GitObjectType.Blob, type);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(5)]
    public void FromPackNumber_NotAnObjectType_Throws(int number)
    {
        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectTypeNames.FromPackNumber(number));
    }
}
