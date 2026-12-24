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

        GitObject? read = pack.Read(PackBuilder.Id(3), 0, (_, _) => null);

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

        GitObject? read = pack.Read(PackBuilder.Id(4), 0, (id, _) => id[0] == 5 ? new GitObject(GitObjectType.Tree, "xyz"u8.ToArray()) : null);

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

        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(4), 0, (_, _) => null));
    }

    [TestMethod]
    [DataRow(new byte[] { 0xb5 })]
    [DataRow(new byte[] { 0xb5, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x7f, 0x78, 0x9c })]
    [DataRow(new byte[] { 0x31, 0x78, 0x9c })]
    [DataRow(new byte[] { 0x51, 0x78, 0x9c })]
    public void Read_EntryCutShortOrOfNoType_Throws(byte[] entry)
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddRaw(PackBuilder.Id(6), entry);
        PackFile pack = Write(repository, builder);

        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(6), 0, (_, _) => null));
    }

    [TestMethod]
    public void Read_EntryAtTheEndOfThePack_Throws()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, [.. new byte[12], 0xb5]);
            PackBuilder builder = new();
            builder.AddRaw(PackBuilder.Id(6), 0xb5);
            PackFile pack = new(path, PackIndex.Load(builder.BuildIndex()));

            Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(6), 0, (_, _) => null));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    [DataRow(1000000L)]
    public void Read_OffsetDeltaOnItselfOrOutsideThePack_Throws(long distance)
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        long offset = builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        long baseOffset = distance == 0 ? long.MinValue : offset - distance;
        byte[] delta = DeltaBuilder.Build(1, 1, DeltaBuilder.Insert(1));
        if (distance < 0)
        {
            builder.AddRaw(PackBuilder.Id(2), [0x61, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x7f]);
        }
        else if (distance == 0)
        {
            builder.AddRaw(PackBuilder.Id(2), [(byte)(0x60 | delta.Length), 0, .. TemporaryGitRepository.Compress(delta)]);
        }
        else
        {
            builder.AddOffsetDelta(PackBuilder.Id(2), baseOffset, delta);
        }

        PackFile pack = Write(repository, builder);

        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read(PackBuilder.Id(2), 0, (_, _) => null));
    }

    [TestMethod]
    public void Read_ChainOfMoreDeltasThanGitMakes_Throws()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        byte[] delta = DeltaBuilder.Build(1, 1, DeltaBuilder.Insert(1));
        long offset = builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        for (int count = 0; count < 9000; count++)
        {
            offset = builder.AddOffsetDelta([2, .. Convert.FromHexString($"{count:x8}"), .. new byte[15]], offset, delta);
        }

        PackFile pack = Write(repository, builder);

        Assert.IsNotNull(pack.Read([2, .. Convert.FromHexString($"{4094:x8}"), .. new byte[15]], 0, (_, _) => null));
        Assert.ThrowsExactly<InvalidDataException>(() => pack.Read([2, .. Convert.FromHexString($"{8999:x8}"), .. new byte[15]], 0, (_, _) => null));
    }

    [TestMethod]
    public void OpenOrNull_PackAndIndexThatBelongTogether_AreOpened()
    {
        using TemporaryGitRepository repository = new();
        string index = WritePair(repository, builder => (builder.BuildPack(), builder.BuildIndex()));

        Assert.IsNotNull(PackFile.OpenOrNull(index));
        Assert.IsNull(PackFile.OpenOrNull(Path.ChangeExtension(index, ".gone.idx")));
        File.Delete(Path.ChangeExtension(index, ".pack"));
        Assert.IsNull(PackFile.OpenOrNull(index));
    }

    [TestMethod]
    [DataRow("short")]
    [DataRow("signature")]
    [DataRow("count")]
    [DataRow("checksum")]
    [DataRow("index")]
    public void OpenOrNull_DamagedPair_IsNull(string damage)
    {
        using TemporaryGitRepository repository = new();
        string index = WritePair(repository, builder =>
        {
            byte[] pack = builder.BuildPack();
            byte[] indexBytes = builder.BuildIndex();
            switch (damage)
            {
                case "short":
                    pack = pack[..20];
                    break;
                case "signature":
                    pack[0]++;
                    break;
                case "count":
                    pack[11]++;
                    break;
                case "checksum":
                    pack[^1]++;
                    break;
                default:
                    indexBytes = indexBytes[..100];
                    break;
            }

            return (pack, indexBytes);
        });

        Assert.IsNull(PackFile.OpenOrNull(index));
    }

    [TestMethod]
    public void Read_IdNotInPack_ReturnsNull()
    {
        using TemporaryGitRepository repository = new();
        PackBuilder builder = new();
        builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        PackFile pack = Write(repository, builder);

        GitObject? read = pack.Read(PackBuilder.Id(2), 0, (_, _) => null);

        Assert.IsNull(read);
    }

    private static string WritePair(TemporaryGitRepository repository, Func<PackBuilder, (byte[] Pack, byte[] Index)> build)
    {
        PackBuilder builder = new();
        builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        (byte[] pack, byte[] index) = build(builder);
        string directory = Path.Combine(repository.ObjectsDirectory, "pack");
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, "p.pack"), pack);
        File.WriteAllBytes(Path.Combine(directory, "p.idx"), index);
        return Path.Combine(directory, "p.idx");
    }

    private static PackFile Write(TemporaryGitRepository repository, PackBuilder builder)
    {
        builder.Write(repository.ObjectsDirectory, "pack-test");
        string packDirectory = Path.Combine(repository.ObjectsDirectory, "pack");
        return new PackFile(Path.Combine(packDirectory, "pack-test.pack"), PackIndex.Load(File.ReadAllBytes(Path.Combine(packDirectory, "pack-test.idx"))));
    }
}
