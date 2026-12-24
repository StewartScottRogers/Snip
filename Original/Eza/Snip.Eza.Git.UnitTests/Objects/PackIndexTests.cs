using Snip.Eza.Git.Objects;

namespace Snip.Eza.Git.UnitTests.Objects;

[TestClass]
public sealed class PackIndexTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void FindOffset_EveryEntry_ReturnsItsOffset(bool largeOffsets)
    {
        PackBuilder builder = new();
        long first = builder.AddWhole(PackBuilder.Id(0, 1), GitObjectType.Blob, [1]);
        long second = builder.AddWhole(PackBuilder.Id(0, 2), GitObjectType.Blob, [2]);
        long third = builder.AddWhole(PackBuilder.Id(0, 3), GitObjectType.Blob, [3]);
        long fourth = builder.AddWhole(PackBuilder.Id(0xab), GitObjectType.Blob, [4]);
        PackIndex index = PackIndex.Load(builder.BuildIndex(largeOffsets));

        long?[] offsets = [index.FindOffset(PackBuilder.Id(0, 1)), index.FindOffset(PackBuilder.Id(0, 2)), index.FindOffset(PackBuilder.Id(0, 3)), index.FindOffset(PackBuilder.Id(0xab))];

        CollectionAssert.AreEqual(new long?[] { first, second, third, fourth }, offsets);
    }

    [TestMethod]
    [DataRow((byte)0, (byte)9)]
    [DataRow((byte)0xab, (byte)1)]
    [DataRow((byte)0x10, (byte)0)]
    public void FindOffset_AbsentId_ReturnsNull(byte first, byte second)
    {
        PackBuilder builder = new();
        builder.AddWhole(PackBuilder.Id(0, 1), GitObjectType.Blob, [1]);
        builder.AddWhole(PackBuilder.Id(0xab), GitObjectType.Blob, [2]);
        PackIndex index = PackIndex.Load(builder.BuildIndex());

        long? offset = index.FindOffset(PackBuilder.Id(first, second));

        Assert.IsNull(offset);
    }

    [TestMethod]
    public void Load_TooShort_Throws()
    {
        Assert.ThrowsExactly<InvalidDataException>(() => PackIndex.Load(new byte[16]));
    }

    [TestMethod]
    [DataRow(0, (byte)0)]
    [DataRow(7, (byte)3)]
    public void Load_WrongMagicOrVersion_Throws(int position, byte value)
    {
        byte[] data = new PackBuilder().BuildIndex();
        data[position] = value;

        Assert.ThrowsExactly<InvalidDataException>(() => PackIndex.Load(data));
    }

    [TestMethod]
    public void Load_MoreObjectsClaimedThanItHolds_Throws()
    {
        byte[] data = new PackBuilder().BuildIndex();
        data[8 + (255 * 4)] = 0xff;

        Assert.ThrowsExactly<InvalidDataException>(() => PackIndex.Load(data));
    }

    [TestMethod]
    public void Load_CountsThatFall_Throws()
    {
        byte[] data = new PackBuilder().BuildIndex();
        data[8] = 1;

        Assert.ThrowsExactly<InvalidDataException>(() => PackIndex.Load(data));
    }

    [TestMethod]
    public void FindOffset_LargeOffsetOutsideTheIndex_Throws()
    {
        PackBuilder builder = new();
        builder.AddWhole(PackBuilder.Id(1), GitObjectType.Blob, [1]);
        byte[] data = builder.BuildIndex(largeOffsets: true);
        data[8 + (256 * 4) + 24 + 1] = 0x7f;
        PackIndex index = PackIndex.Load(data);

        Assert.ThrowsExactly<InvalidDataException>(() => index.FindOffset(PackBuilder.Id(1)));
    }
}
