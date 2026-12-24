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
        string deltaId = GitObjectHasher.HashBlob("hell"u8);
        second.AddReferenceDelta(Convert.FromHexString(deltaId), Convert.FromHexString(baseId), DeltaBuilder.Build(6, 4, DeltaBuilder.Copy(0, 4)));
        second.Write(repository.ObjectsDirectory, "pack-b");
        GitObjectDatabase database = GitObjectDatabase.Open(repository.Location);

        GitObject? read = database.Read(deltaId);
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

    [TestMethod]
    public void Read_BytesThatDoNotGiveTheId_Throws()
    {
        using TemporaryGitRepository repository = new();
        string id = new('1', 40);
        repository.WriteLooseRaw(id, "blob 1\0x"u8.ToArray());

        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectDatabase.Open(repository.Location).Read(id));
    }

    [TestMethod]
    public void Read_ReferenceDeltasOnEachOther_Throws()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddReferenceDelta(PackBuilder.Id(1), PackBuilder.Id(2), DeltaBuilder.Build(1, 1, DeltaBuilder.Insert(1)));
        builder.AddReferenceDelta(PackBuilder.Id(2), PackBuilder.Id(1), DeltaBuilder.Build(1, 1, DeltaBuilder.Insert(1)));
        builder.Write(repository.ObjectsDirectory, "pack-a");

        Assert.ThrowsExactly<InvalidDataException>(() => GitObjectDatabase.Open(repository.Location).Read(Convert.ToHexStringLower(PackBuilder.Id(1))));
    }

    [TestMethod]
    public void Read_ObjectOnlyInAnAlternate_IsFoundThoughAlternatesLoop()
    {
        using TemporaryGitRepository repository = new();
        using TemporaryGitRepository other = new();
        string id = other.WriteLoose(GitObjectType.Blob, [7]);
        repository.WriteGitFile("objects/info/alternates", "# elsewhere\n\n" + other.ObjectsDirectory + "\ngone\n");
        other.WriteGitFile("objects/info/alternates", repository.ObjectsDirectory + "\n");

        CollectionAssert.AreEqual(new byte[] { 7 }, GitObjectDatabase.Open(repository.Location).ReadContent(id, GitObjectType.Blob));
    }

    [TestMethod]
    public void Read_ObjectBehindTooManyAlternates_IsNull()
    {
        using TemporaryGitRepository repository = new();
        for (int level = 0; level < 7; level++)
        {
            repository.WriteGitFile($"objects/{level}/info/alternates", $"../{level + 1}\n");
        }

        string id = repository.WriteLoose(GitObjectType.Blob, [7]);
        Directory.CreateDirectory(Path.Combine(repository.ObjectsDirectory, "7"));
        Directory.Move(Path.Combine(repository.ObjectsDirectory, id[..2]), Path.Combine(repository.ObjectsDirectory, "7", id[..2]));

        Assert.IsNull(new GitObjectDatabase(Path.Combine(repository.ObjectsDirectory, "0")).Read(id));
        Assert.IsNotNull(new GitObjectDatabase(Path.Combine(repository.ObjectsDirectory, "2")).Read(id));
    }
}
