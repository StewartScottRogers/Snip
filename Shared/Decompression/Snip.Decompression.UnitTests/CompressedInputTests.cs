namespace Snip.Decompression.UnitTests;

/// <summary>Reading compressed data through a buffer smaller than the data.</summary>
[TestClass]
public sealed class CompressedInputTests
{
    private const int Length = 200_000;

    private static readonly byte[] Bytes = [.. Enumerable.Range(0, Length).Select(index => (byte)(index % 251))];

    [TestMethod]
    public void ReadByte_WholeStream_GivesEachByteAndPosition()
    {
        CompressedInput input = Decompressed.Input(Bytes);

        for (int index = 0; index < Length; index++)
        {
            Assert.AreEqual(index, input.Position);
            Assert.AreEqual(Bytes[index], input.ReadByte());
        }

        Assert.IsTrue(input.IsAtEnd);
        DataErrorAssert.IsTruncated(() => input.ReadByte());
        Assert.AreEqual(Length, input.Position);
    }

    [TestMethod]
    public void ReadBytes_MoreThanTheBufferHolds_GivesThemAll()
    {
        CompressedInput input = Decompressed.Input(Bytes);
        input.ReadByte();

        CollectionAssert.AreEqual(Bytes[1..150_001], input.ReadBytes(150_000).ToArray());

        Assert.AreEqual(150_001, input.Position);
        Assert.AreEqual(Bytes[150_001], input.ReadByte());
    }

    [TestMethod]
    public void ReadBytes_MoreThanAreLeft_IsTruncated()
    {
        CompressedInput input = Decompressed.Input([1, 2, 3]);

        DataErrorAssert.IsTruncated(() => input.ReadBytes(4));
    }

    [TestMethod]
    public void Peek_Bytes_LeavesThemToBeRead()
    {
        CompressedInput input = Decompressed.Input([1, 2, 3]);
        input.ReadByte();

        CollectionAssert.AreEqual(new byte[] { 2 }, input.Peek(1).ToArray());
        CollectionAssert.AreEqual(new byte[] { 2, 3 }, input.Peek(6).ToArray());
        Assert.AreEqual(1, input.Position);
        Assert.IsFalse(input.IsAtEnd);
        Assert.AreEqual(2, input.ReadByte());
    }
}
