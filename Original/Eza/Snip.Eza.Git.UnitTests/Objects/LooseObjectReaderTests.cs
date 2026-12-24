using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class LooseObjectReaderTests
{
    [TestMethod]
    public void Read_WrittenBlob_ReturnsTypeAndContent()
    {
        using TemporaryGitRepository repository = new();
        string id = repository.WriteLoose(GitObjectType.Blob, "hello\n"u8.ToArray());

        GitObject? read = LooseObjectReader.Read(repository.ObjectsDirectory, id);

        Assert.IsNotNull(read);
        Assert.AreEqual(GitObjectType.Blob, read.Type);
        CollectionAssert.AreEqual("hello\n"u8.ToArray(), read.Content);
    }

    [TestMethod]
    public void Read_MissingObject_ReturnsNull()
    {
        using TemporaryGitRepository repository = new();

        GitObject? read = LooseObjectReader.Read(repository.ObjectsDirectory, "ce013625030ba8dba906f756967f9e9ca394464a");

        Assert.IsNull(read);
    }

    [TestMethod]
    [DataRow("blob 5")]
    [DataRow("blob\0")]
    [DataRow("blob 5\0abc")]
    public void Parse_NoTypeAndSizeHeader_Throws(string raw)
    {
        Assert.ThrowsExactly<InvalidDataException>(() => LooseObjectReader.Parse(System.Text.Encoding.ASCII.GetBytes(raw)));
    }
}
