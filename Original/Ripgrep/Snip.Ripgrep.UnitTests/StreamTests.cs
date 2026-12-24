using System.Text;
using Snip.Ripgrep.Searching;

namespace Snip.Ripgrep;

[TestClass]
public sealed class StreamTests
{
    [TestMethod]
    public void Utf8TextStream_CharacterSplitBetweenWrites_IsWrittenWhole()
    {
        using StringWriter text = new();
        using Stream stream = Utf8TextStream.For(text);

        stream.Write([0xC3], 0, 1);
        stream.Write([0xA9, (byte)'x'], 0, 2);
        stream.Flush();

        Assert.AreEqual("éx", text.ToString());
    }

    [TestMethod]
    public void Utf8TextStream_For_StreamWriter_IsTheBytesUnderIt()
    {
        using MemoryStream bytes = new();
        using StreamWriter writer = new(bytes);

        Assert.AreSame(bytes, Utf8TextStream.For(writer));
    }

    [TestMethod]
    public void Utf8TextStream_OnlyWrites()
    {
        using Utf8TextStream stream = new(TextWriter.Null);

        Assert.IsTrue(stream.CanWrite);
        Assert.IsFalse(stream.CanRead);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.ReadByte());
        AssertCannotSeek(stream);
    }

    [TestMethod]
    public void RustBufferedInput_OnlyReads()
    {
        using RustBufferedInput stream = new(new MemoryStream("ab"u8.ToArray()), capacity: 4);

        Assert.IsTrue(stream.CanRead);
        Assert.IsFalse(stream.CanWrite);
        Assert.AreEqual('a', stream.ReadByte());
        stream.Flush();
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([1], 0, 1));
        AssertCannotSeek(stream);
    }

    [TestMethod]
    public void Utf8ReaderStream_OnlyReads()
    {
        using Utf8ReaderStream stream = new(new StringReader("ab"));

        Assert.IsTrue(stream.CanRead);
        Assert.IsFalse(stream.CanWrite);
        Assert.AreEqual('a', stream.ReadByte());
        stream.Flush();
        Assert.AreEqual('b', stream.ReadByte());
        Assert.AreEqual(-1, stream.ReadByte());
        Assert.AreEqual(-1, stream.ReadByte());
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([1], 0, 1));
        AssertCannotSeek(stream);
    }

    [TestMethod]
    public void Utf8ReaderStream_HalfACharacterAtTheEnd_IsReplaced()
    {
        using Utf8ReaderStream stream = new(new StringReader("a\ud83d"));
        byte[] buffer = new byte[8];

        int length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);

        CollectionAssert.AreEqual(new byte[] { (byte)'a', 0xEF, 0xBF, 0xBD }, buffer[..length]);
    }

    [TestMethod]
    public void RustBufferedInput_ShortReads_AreServedFromTheBufferAndLongOnesGoPastIt()
    {
        using RustBufferedInput stream = new(new MemoryStream("abcdefghijk"u8.ToArray()), capacity: 4);
        byte[] buffer = new byte[8];

        int[] reads = [stream.Read(buffer, 0, 3), stream.Read(buffer, 0, 8), stream.Read(buffer, 0, 5), stream.Read(buffer, 0, 3), stream.Read(buffer, 0, 3)];

        CollectionAssert.AreEqual(new[] { 3, 1, 5, 2, 0 }, reads);
    }

    [TestMethod]
    public void StandardInput_StreamReader_IsReadAsItsBytes()
    {
        using MemoryStream bytes = new([0xFF, (byte)'a']);
        using StreamReader reader = new(bytes);
        StandardInput input = new(reader);

        Assert.AreSame(bytes, input.Open());
        Assert.AreEqual("\uFFFDa", input.ReadText());
        Assert.IsTrue(input.IsConsumed);
    }

    [TestMethod]
    public void ByteOffsets_Map_TellsWhereEachCharacterStarts()
    {
        byte[] bytes = [(byte)'a', 0xC3, 0xA9, 0xFF, .. "\U0001F600"u8, (byte)'z'];

        CollectionAssert.AreEqual(new[] { 0, 1 }, ByteOffsets.Map("a"u8, 1));
        CollectionAssert.AreEqual(new[] { 0, 1, 3, 4, 4, 8, 9 }, ByteOffsets.Map(bytes, Encoding.UTF8.GetString(bytes).Length));
    }

    private static void AssertCannotSeek(Stream stream)
    {
        Assert.IsFalse(stream.CanSeek);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
    }
}
