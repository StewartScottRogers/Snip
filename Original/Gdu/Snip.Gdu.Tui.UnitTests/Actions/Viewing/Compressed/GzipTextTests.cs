namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>The messages were measured from gdu 6.0.0 for files like these, but for the one of damaged deflate data, where gdu adds the offset.</summary>
[TestClass]
public sealed class GzipTextTests
{
    private static readonly byte[] Whole = CompressedSamples.Gzip("one\ntwo\n");

    [TestMethod]
    public void Decompress_SeveralMembers_AreOneText() =>
        Assert.AreEqual("one\ntwo\nthree\n", CompressedSamples.ReadAll([.. Whole, .. CompressedSamples.Gzip("three\n")]));

    [TestMethod]
    public void Decompress_EmptyMember_HasNoText() => Assert.AreEqual("three\n", CompressedSamples.ReadAll([.. EmptyMember, .. CompressedSamples.Gzip("three\n")]));

    [TestMethod]
    [DataRow(-8, "one\ntwo\n! gzip: invalid checksum")]
    [DataRow(-1, "one\ntwo\n! gzip: invalid checksum")]
    public void Decompress_WrongTrailer_IsAfterTheText(int fromEnd, string expected)
    {
        byte[] damaged = [.. Whole];
        damaged[^-fromEnd] ^= 1;

        Assert.AreEqual(expected, CompressedSamples.ReadAll(damaged));
    }

    [TestMethod]
    public void Decompress_CutOff_GivesTheTextBefore()
    {
        Assert.AreEqual("one\ntwo\n! unexpected EOF", CompressedSamples.ReadAll(Whole[..^3]));
        Assert.EndsWith("! unexpected EOF", CompressedSamples.ReadAll(Whole[..^10]));
        Assert.AreEqual("! unexpected EOF", CompressedSamples.ReadAll(Whole[..10]));
    }

    [TestMethod]
    public void Decompress_ReservedBlockType_IsCorrupt() =>
        Assert.AreEqual("! flate: corrupt input", CompressedSamples.ReadAll([.. Whole[..10], 0xFF, 0xFF, 0xFF, 0xFF]));

    [TestMethod]
    [DataRow("garbage after", "one\ntwo\n! gzip: invalid header")]
    [DataRow("short", "one\ntwo\n! unexpected EOF")]
    public void Decompress_DataAfterAMember_IsRefusedAsGoDoes(string after, string expected) =>
        Assert.AreEqual(expected, CompressedSamples.ReadAll([.. Whole, .. System.Text.Encoding.ASCII.GetBytes(after)]));

    [TestMethod]
    public void Decompress_HeaderFields_AreSkipped()
    {
        byte[] fields = [0x1F, 0x8B, 8, 4 | 8 | 16, 0, 0, 0, 0, 0, 0, 2, 0, 9, 9, (byte)'n', 0, (byte)'c', (byte)'d', 0];

        Assert.AreEqual("one\ntwo\n", CompressedSamples.ReadAll([.. fields, .. Whole[10..]]));
    }

    [TestMethod]
    public void Decompress_HeaderChecksum_IsChecked()
    {
        byte[] header = [0x1F, 0x8B, 8, 2, 0, 0, 0, 0, 0, 0];
        uint crc = GzipCrc32.Append(0, header);

        Assert.AreEqual("one\ntwo\n", CompressedSamples.ReadAll([.. header, (byte)crc, (byte)(crc >> 8), .. Whole[10..]]));
        Assert.AreEqual("! error creating gzip reader: gzip: invalid header", CompressedSamples.ReadAll([.. header, (byte)~crc, (byte)(crc >> 8), .. Whole[10..]]));
    }

    [TestMethod]
    public void Decompress_NameWithoutEnd_IsRefusedAfter512Bytes()
    {
        byte[] name = [0x1F, 0x8B, 8, 8, 0, 0, 0, 0, 0, 0, .. Enumerable.Repeat((byte)'n', 10_000)];

        Assert.AreEqual("! error creating gzip reader: gzip: invalid header", CompressedSamples.ReadAll(name));
    }

    [TestMethod]
    public void Decompress_HeaderCutOff_IsRefusedBeforeAnyText() =>
        Assert.AreEqual("! error creating gzip reader: unexpected EOF", CompressedSamples.ReadAll([0x1F, 0x8B, 8, 0xFF]));

    [TestMethod]
    public void Decompress_AnyByteChanged_GivesTextOrAReason()
    {
        for (int index = 3; index < Whole.Length; index++)
        {
            byte[] damaged = [.. Whole];
            damaged[index] ^= 0x55;

            Assert.IsNotNull(CompressedSamples.ReadAll(damaged));
        }
    }

    [TestMethod]
    public void MemberBody_OnlyReads()
    {
        using GzipMemberBody body = new(new Snip.Decompression.CompressedInput(new MemoryStream([1, 2])));
        byte[] buffer = new byte[4];

        Assert.IsTrue(body.CanRead);
        Assert.IsFalse(body.CanSeek || body.CanWrite);
        body.Flush();
        Assert.AreEqual(1, body.Read(buffer, 1, 3));
        Assert.AreEqual(1, buffer[1]);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = body.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => _ = body.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => body.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => body.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => body.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => body.Write(buffer, 0, 1));
    }

    private static byte[] EmptyMember => [0x1F, 0x8B, 8, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0];
}
