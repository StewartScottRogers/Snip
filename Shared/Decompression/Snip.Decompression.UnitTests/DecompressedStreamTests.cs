using System.Text;

namespace Snip.Decompression.UnitTests;

/// <summary>Decompressed segments read as a stream.</summary>
[TestClass]
public sealed class DecompressedStreamTests
{
    [TestMethod]
    public void Read_FileLongerThanASegment_GivesItsText()
    {
        using DecompressedStream stream = new(new XzDecoder().DecodeStream(Decompressed.Input(CompressedFixtures.FarXz)));
        using StreamReader reader = new(stream, Encoding.ASCII);

        Assert.AreEqual(CompressedFixtures.FarText, reader.ReadToEnd());
        Assert.AreEqual(0, stream.Read(new byte[1], 0, 1));
    }

    [TestMethod]
    public void Read_SegmentsOfAnyLength_AreJoined()
    {
        using DecompressedStream stream = new([.. new[] { "ab", "", "c" }.Select(text => new ReadOnlyMemory<byte>(Encoding.ASCII.GetBytes(text)))]);

        Assert.AreEqual(0, stream.Read([]));
        Assert.AreEqual('a', stream.ReadByte());
        Assert.AreEqual(1, stream.Read(new byte[5], 0, 5));
        Assert.AreEqual('c', stream.ReadByte());
        Assert.AreEqual(-1, stream.ReadByte());
    }

    [TestMethod]
    public void Read_DamagedFile_GivesTheTextBeforeAndThenFailsEveryTime()
    {
        using DecompressedStream stream = new(new XzDecoder().DecodeStream(Decompressed.Input(CompressedFixtures.SmallXzWithCrc64[..^21])));
        byte[] text = new byte[100];

        Assert.AreEqual(CompressedFixtures.SmallText, Encoding.ASCII.GetString(text, 0, stream.Read(text, 0, 100)));
        DataErrorAssert.IsTruncated(() => stream.ReadByte());
        DataErrorAssert.IsTruncated(() => stream.ReadByte());
    }

    [TestMethod]
    public void Stream_AnythingButReading_IsNotSupported()
    {
        using DecompressedStream stream = new([]);
        stream.Flush();

        Assert.IsTrue(stream.CanRead);
        Assert.IsFalse(stream.CanSeek);
        Assert.IsFalse(stream.CanWrite);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([0], 0, 1));
    }
}
