using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class PackFileTests
{
    [TestMethod]
    public void Read_OffsetDeltaChain_AppliesEveryDelta()
    {
        using TemporaryGitRepository repository = new();
        byte[] baseContent = new byte[300];
        new Random(1).NextBytes(baseContent);
        PackBuilder builder = new();
        long baseOffset = builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, baseContent);
        long middleOffset = builder.AddOffsetDelta(PackBuilder.Id(2), baseOffset, DeltaBuilder.Build(300, 301, DeltaBuilder.Copy(0, 300), DeltaBuilder.Insert(65)));
        builder.AddOffsetDelta(PackBuilder.Id(3), middleOffset, DeltaBuilder.Build(301, 2, DeltaBuilder.Copy(300, 1), DeltaBuilder.Insert(66)));
        PackFile pack = Write(repository, builder);

        GitObject? read = pack.Read(PackBuilder.Id(3), _ => null);

        Assert.IsNotNull(read);
        Assert.AreEqual(GitObjectType.Blob, read.Type);
        CollectionAssert.AreEqual("AB"u8.ToArray(), read.Content);
        Assert.IsGreaterThan(128, middleOffset - baseOffset);
    }

    [TestMethod]
    public void Read_ReferenceDelta_ReadsItsBaseThroughTheCallback()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddReferenceDelta(PackBuilder.Id(4), PackBuilder.Id(5), DeltaBuilder.Build(3, 2, DeltaBuilder.Copy(1, 2)));
        PackFile pack = Write(repository, builder);

        GitObject? read = pack.Read(PackBuilder.Id(4), id => id[0] == 5 ? new GitObject(GitObjectType.Tree, "xyz"u8.ToArray()) : null);

        Assert.IsNotNull(read);
        Assert.AreEqual(GitObjectType.Tree, read.Type);
        CollectionAssert.AreEqual("yz"u8.ToArray(), read.Content);
    }

    [TestMethod]
    public void Read_ReferenceDeltaWithMissingBase_Throws()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddReferenceDelta(PackBuilder.Id(4), PackBuilder.Id(5), DeltaBuilder.Build(3, 2, DeltaBuilder.Copy(1, 2)));
        PackFile pack = Write(repository, builder);

        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(4), _ => null));
    }

    [TestMethod]
    public void Read_EntryCutShort_Throws()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddTruncated(PackBuilder.Id(6));
        PackFile pack = Write(repository, builder);

        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(6), _ => null));
    }

    [TestMethod]
    public void Read_IdNotInPack_ReturnsNull()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        PackFile pack = Write(repository, builder);

        GitObject? read = pack.Read(PackBuilder.Id(2), _ => null);

        Assert.IsNull(read);
    }

    private static PackFile Write(TemporaryGitRepository repository, PackBuilder builder)
    {
        builder.Write(repository.ObjectsDirectory, "pack-test");
        string packDirectory = Path.Combine(repository.ObjectsDirectory, "pack");
        return new PackFile(Path.Combine(packDirectory, "pack-test.pack"), PackIndex.Load(File.ReadAllBytes(Path.Combine(packDirectory, "pack-test.idx"))));
    }
}
