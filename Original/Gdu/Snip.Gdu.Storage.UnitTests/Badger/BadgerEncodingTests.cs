using System.Text;

namespace Snip.Gdu.Storage.Badger;

/// <summary>The numbers, messages, checksums and compression of badger's files.</summary>
[TestClass]
public sealed class BadgerEncodingTests
{
    [TestMethod]
    [DataRow("123456789", 0xE3069283u)]
    [DataRow("", 0u)]
    public void Crc32C_KnownText_IsCastagnolis(string text, uint expected) => Assert.AreEqual(expected, ByteReading.Crc32C(Encoding.ASCII.GetBytes(text)));

    [TestMethod]
    [DataRow(-1L, 1L)]
    [DataRow(0L, -1L)]
    [DataRow(0L, 5L)]
    [DataRow(4L, 1L)]
    public void Slice_OutsideTheData_IsCorrupt(long offset, long length) =>
        Assert.ThrowsExactly<BadgerCorruptException>(() => ByteReading.Slice(new byte[4], offset, length));

    [TestMethod]
    [DataRow(new byte[] { 0x80 }, DisplayName = "cut short")]
    [DataRow(new byte[] { 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x01 }, DisplayName = "too long")]
    public void TryReadVarint_NoNumber_IsFalse(byte[] data)
    {
        int offset = 0;

        Assert.IsFalse(ByteReading.TryReadVarint(data, ref offset, out _));
    }

    [TestMethod]
    public void ProtoMessage_Fields_ReadBackAndFixedWidthsAreSkipped()
    {
        List<byte> message = [];
        ProtoMessage.WriteNumber(message, 1, 300);
        ProtoMessage.WriteNumber(message, 2, 0);
        message.AddRange([(3 << 3) | 1, 1, 2, 3, 4, 5, 6, 7, 8]);
        message.AddRange([(4 << 3) | 5, 1, 2, 3, 4]);
        ProtoMessage.WriteBytes(message, 5, "ab"u8);

        ProtoField[] fields = [.. ProtoMessage.Read(message.ToArray())];

        CollectionAssert.AreEqual(new[] { 1, 5 }, fields.Select(field => field.Number).ToArray());
        Assert.AreEqual(300UL, fields[0].Value);
        CollectionAssert.AreEqual("ab"u8.ToArray(), fields[1].Bytes.ToArray());
    }

    [TestMethod]
    [DataRow(new byte[] { 0x00, 0x01 }, DisplayName = "field 0")]
    [DataRow(new byte[] { 0x80, 0x80, 0x80, 0x80, 0x80, 0x01 }, DisplayName = "field beyond int")]
    [DataRow(new byte[] { 0x0B }, DisplayName = "a group")]
    [DataRow(new byte[] { 0x08 }, DisplayName = "no value")]
    [DataRow(new byte[] { 0x12, 0x05, 0x01 }, DisplayName = "bytes cut short")]
    [DataRow(new byte[] { 0x12, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01 }, DisplayName = "a huge length")]
    [DataRow(new byte[] { 0x19, 0x01 }, DisplayName = "eight bytes cut short")]
    public void ProtoMessage_Malformed_IsCorrupt(byte[] message) =>
        Assert.ThrowsExactly<BadgerCorruptException>(() => ProtoMessage.Read(message).ToArray());

    [TestMethod]
    public void SnappyDecode_EveryElement_CopiesWhatItSays()
    {
        // "abcd", a copy of each width, and one that overlaps what it writes.
        byte[] input =
        [
            30,
            3 << 2, (byte)'a', (byte)'b', (byte)'c', (byte)'d',
            0b000_000_01, 4,
            (3 << 2) | 2, 4, 0,
            (3 << 2) | 3, 4, 0, 0, 0,
            (13 << 2) | 2, 1, 0,
        ];

        byte[] output = SnappyBlock.Decode(input, new BadgerBudget(100));

        Assert.AreEqual("abcdabcdabcdabcddddddddddddddd", Encoding.ASCII.GetString(output));
    }

    [TestMethod]
    public void SnappyDecode_LiteralWithItsLengthInAByte_IsCopied()
    {
        byte[] text = [.. Enumerable.Range(0, 100).Select(number => (byte)number)];

        CollectionAssert.AreEqual(text, SnappyBlock.Decode([100, 60 << 2, 99, .. text], new BadgerBudget(100)));
    }

    [TestMethod]
    [DataRow(new byte[] { }, DisplayName = "nothing")]
    [DataRow(new byte[] { 0xFF, 0x7F }, DisplayName = "a length no input makes")]
    [DataRow(new byte[] { 2, 0x00, 0x41 }, DisplayName = "shorter than it says")]
    [DataRow(new byte[] { 2, 0x04, 0x41 }, DisplayName = "a literal cut short")]
    [DataRow(new byte[] { 1, 0x04, 0x41, 0x42 }, DisplayName = "a literal too long")]
    [DataRow(new byte[] { 4, 0x00, 0x41, 0x01 }, DisplayName = "a copy cut short")]
    [DataRow(new byte[] { 8, 0x00, 0x41, 0x01, 0x00 }, DisplayName = "a copy of nothing")]
    [DataRow(new byte[] { 8, 0x00, 0x41, 0x01, 0x02 }, DisplayName = "a copy from before the start")]
    [DataRow(new byte[] { 2, 0x00, 0x41, 0x01, 0x01 }, DisplayName = "a copy too long")]
    [DataRow(new byte[] { 4, 0xF0 }, DisplayName = "a literal length cut short")]
    public void SnappyDecode_Malformed_IsCorrupt(byte[] input) =>
        Assert.ThrowsExactly<BadgerCorruptException>(() => SnappyBlock.Decode(input, new BadgerBudget(100)));

    [TestMethod]
    public void Budget_UsedUp_IsCorrupt()
    {
        BadgerBudget budget = BadgerBudget.ForFiles(-1);

        budget.Charge(64 * 1024 * 1024);

        Assert.ThrowsExactly<BadgerCorruptException>(() => budget.Charge(1));
        Assert.AreEqual("the database is damaged", new BadgerCorruptException().Message);
    }
}
