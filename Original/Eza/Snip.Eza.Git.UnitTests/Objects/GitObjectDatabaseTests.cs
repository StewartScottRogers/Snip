using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class GitObjectDatabaseTests
{
    [TestMethod]
    public void Read_LooseObjectByUppercaseId_ReturnsIt()
    {
        using TemporaryGitRepository repository = new();
        string id = repository.WriteLoose(GitObjectType.Blob, "hello\n"u8.ToArray());
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        GitObject? read = database.Read(id.ToUpperInvariant());

        Assert.IsNotNull(read);
        CollectionAssert.AreEqual("hello\n"u8.ToArray(), read.Content);
    }

    [TestMethod]
    public void Read_NoPackFolderAndNoLooseObject_ReturnsNull()
    {
        using TemporaryGitRepository repository = new();
        GitObjectDatabase database = new(repository.ObjectsDirectory);

        GitObject? read = database.Read("ce013625030ba8dba906f756967f9e9ca394464a");

        Assert.IsNull(read);
    }

    [TestMethod]
    public void Read_ReferenceDeltaInSecondPackOnALooseBase_ResolvesTheBase()
    {
        using TemporaryGitRepository repository = new();
        string baseId = repository.WriteLoose(GitObjectType.Blob, "hello\n"u8.ToArray());
        PackBuilder first = new();
        first.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        first.Write(repository.ObjectsDirectory, "pack-a");
        PackBuilder second = new();
        second.AddReferenceDelta(PackBuilder.Id(2), Convert.FromHexString(baseId), DeltaBuilder.Build(6, 4, DeltaBuilder.Copy(0, 4)));
        second.Write(repository.ObjectsDirectory, "pack-b");
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        GitObject? read = database.Read(Convert.ToHexStringLower(PackBuilder.Id(2)));
        GitObject? absent = database.Read(Convert.ToHexStringLower(PackBuilder.Id(3)));

        Assert.IsNotNull(read);
        CollectionAssert.AreEqual("hell"u8.ToArray(), read.Content);
        Assert.IsNull(absent);
    }

    [TestMethod]
    public void ReadContent_ObjectOfTheGivenType_ReturnsItsContent()
    {
        using TemporaryGitRepository repository = new();
        string id = repository.WriteLoose(GitObjectType.Blob, [5]);
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        byte[] content = database.ReadContent(id, GitObjectType.Blob);

        CollectionAssert.AreEqual(new byte[] { 5 }, content);
    }

    [TestMethod]
    public void ReadContent_ObjectOfAnotherType_Throws()
    {
        using TemporaryGitRepository repository = new();
        string id = repository.WriteLoose(GitObjectType.Blob, [5]);
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        Assert.ThrowsExactly<InvalidDataException>(() => database.ReadContent(id, GitObjectType.Tree));
    }

    [TestMethod]
    public void ReadContent_MissingObject_Throws()
    {
        using TemporaryGitRepository repository = new();
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        Assert.ThrowsExactly<InvalidDataException>(() => database.ReadContent("ce013625030ba8dba906f756967f9e9ca394464a", GitObjectType.Blob));
    }
}
