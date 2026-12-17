using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins GitObjectStore's reading of loose objects, packs and deltas.</summary>
[TestClass]
public sealed class GitObjectStoreTests
{
    private static readonly byte[] BaseContent = GitFixture.Ascii("one\ntwo\nthree\n");
    private static readonly byte[] TargetContent = GitFixture.Ascii("one\ntwo\nfour\n");

    // Copy 8 bytes from offset 0, then insert "four\n".
    private static readonly byte[] Delta = [.. GitFixture.SizeVarint(BaseContent.Length), .. GitFixture.SizeVarint(TargetContent.Length), 0x90, 8, 5, .. GitFixture.Ascii("four\n")];

    [TestMethod]
    public void ReadBlob_LooseBlob_ReturnsContent()
    {
        GitFixture fixture = new();
        string id = fixture.AddLooseObject("blob", BaseContent);

        CollectionAssert.AreEqual(BaseContent, Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    public void ReadBlob_LooseCommit_IsNull()
    {
        GitFixture fixture = new();
        string id = fixture.AddLooseObject("commit", BaseContent);

        Assert.IsNull(Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    [DataRow("blob 3")]
    [DataRow("thing 3\0abc")]
    public void ReadBlob_LooseObjectWithBadHeader_Throws(string stored)
    {
        GitFixture fixture = new();
        string id = new('1', 40);
        fixture.AddRawLooseObject(id, GitFixture.Deflate(GitFixture.Ascii(stored)));

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ReadBlob_PackedBlobAndOffsetDelta_ResolvesBoth(bool largeOffsets)
    {
        GitFixture fixture = new();
        string baseId = GitFixture.ObjectId("blob", BaseContent);
        string targetId = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(baseId, 3, BaseContent), new PackEntry(targetId, 6, Delta, BaseOffset: 12)], largeOffsets);

        CollectionAssert.AreEqual(BaseContent, Store(fixture).ReadBlob(baseId));
        CollectionAssert.AreEqual(TargetContent, Store(fixture).ReadBlob(targetId));
    }

    [TestMethod]
    public void ReadBlob_ReferenceDeltaOnLooseBase_Resolves()
    {
        GitFixture fixture = new();
        string baseId = fixture.AddLooseObject("blob", BaseContent);
        string targetId = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(targetId, 7, Delta, BaseId: baseId)]);

        CollectionAssert.AreEqual(TargetContent, Store(fixture).ReadBlob(targetId));
    }

    [TestMethod]
    public void ReadBlob_ObjectInSecondPack_SearchesEveryPack()
    {
        GitFixture fixture = new();
        string baseId = GitFixture.ObjectId("blob", BaseContent);
        string otherId = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(otherId, 3, TargetContent)]);
        fixture.AddPack("b", [new PackEntry(baseId, 3, BaseContent)]);

        CollectionAssert.AreEqual(BaseContent, Store(fixture).ReadBlob(baseId));
        Assert.IsNull(Store(fixture).ReadBlob(new string('0', 40)));
        Assert.IsNull(Store(fixture).ReadBlob(new string('f', 40)));
    }

    [TestMethod]
    public void ReadBlob_PackOfManyObjects_FindsEachByBinarySearch()
    {
        GitFixture fixture = new();
        List<byte[]> contents = [.. Enumerable.Range(0, 9).Select(number => GitFixture.Ascii($"content number {number} is longer than sixteen bytes\n"))];
        fixture.AddPack("a", [.. contents.Select(content => new PackEntry(GitFixture.ObjectId("blob", content), 3, content))]);

        foreach (byte[] content in contents)
        {
            string id = GitFixture.ObjectId("blob", content);
            CollectionAssert.AreEqual(content, Store(fixture).ReadBlob(id));
            Assert.IsNull(Store(fixture).ReadBlob(id[..39] + (id[39] == '0' ? '1' : '0')));
        }
    }

    [TestMethod]
    [DataRow("aa05")]
    [DataRow("aa30")]
    [DataRow("aa00000000000000000000000000000000000001")]
    public void ReadBlob_MissingNameSharingAFirstByte_IsNull(string prefix)
    {
        GitFixture fixture = new();
        List<(byte[] Id, long Offset)> names = [.. new[] { "aa00", "aa11", "aa22" }.Select(name => (Convert.FromHexString(name.PadRight(40, '0')), 12L))];
        fixture.Files.Add(Path.Combine(fixture.Objects, "pack", "pack-x.idx"), GitFixture.PackIndex(names, false));

        Assert.IsNull(Store(fixture).ReadBlob(prefix.PadRight(40, '0')));
    }

    [TestMethod]
    public void ReadBlob_ReferenceDeltaWithMissingBase_Throws()
    {
        GitFixture fixture = new();
        string targetId = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(targetId, 7, Delta, BaseId: new string('e', 40))]);

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(targetId));
    }

    [TestMethod]
    public void ReadBlob_ReferenceDeltaOnItself_ThrowsAtTheDepthLimit()
    {
        GitFixture fixture = new();
        string id = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(id, 7, Delta, BaseId: id)]);

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(5)]
    public void ReadBlob_PackEntryOfUnknownType_Throws(int type)
    {
        GitFixture fixture = new();
        string id = GitFixture.ObjectId("blob", BaseContent);
        fixture.AddPack("a", [new PackEntry(id, type, BaseContent)]);

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    [DataRow(12L)]
    [DataRow(1000L)]
    public void ReadBlob_OffsetDeltaOutsideThePack_Throws(long distance)
    {
        GitFixture fixture = new();
        string id = GitFixture.ObjectId("blob", TargetContent);
        fixture.AddPack("a", [new PackEntry(id, 6, Delta, BaseOffset: 12 - distance)]);

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    public void ReadBlob_PackEntryOffsetPastTheEnd_Throws()
    {
        GitFixture fixture = new();
        string id = GitFixture.ObjectId("blob", BaseContent);
        string directory = Path.Combine(fixture.Objects, "pack");
        fixture.Files.Add(Path.Combine(directory, "pack-x.pack"), GitFixture.Ascii("PACK"));
        fixture.Files.Add(Path.Combine(directory, "pack-x.idx"), GitFixture.PackIndex([(Convert.FromHexString(id), 100)], false));

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(id));
    }

    [TestMethod]
    [DataRow(0xFF744F63u, 1u)]
    [DataRow(0x12345678u, 2u)]
    public void ReadBlob_PackIndexWithWrongHeader_Throws(uint signature, uint version)
    {
        GitFixture fixture = new();
        fixture.Files.Add(Path.Combine(fixture.Objects, "pack", "pack-x.idx"), [.. GitFixture.BigEndian(signature), .. GitFixture.BigEndian(version)]);

        Assert.ThrowsExactly<InvalidDataException>(() => Store(fixture).ReadBlob(new string('a', 40)));
    }

    private static GitObjectStore Store(GitFixture fixture) => new(fixture.Objects, fixture.Files);
}
