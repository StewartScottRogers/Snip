using System.Text;
using Snip.StandardStreams;

namespace Snip.Fd;

[TestClass]
public sealed class TextWriterByteStreamTests
{
    [TestMethod]
    public void Write_WithUtf8Bytes_WritesTheDecodedText()
    {
        using StringWriter writer = new();
        using TextWriterByteStream stream = new(writer);
        byte[] bytes = Encoding.UTF8.GetBytes("xhé\n");

        stream.Write(bytes, 1, bytes.Length - 1);
        stream.Flush();

        Assert.AreEqual("hé\n", writer.ToString());
    }

    [TestMethod]
    public void Write_WithASequenceSplitAcrossWrites_DecodesItOnceWhole()
    {
        using StringWriter writer = new();
        using TextWriterByteStream stream = new(writer);
        byte[] bytes = Encoding.UTF8.GetBytes("é");

        stream.Write(bytes, 0, 1);
        string afterFirst = writer.ToString();
        stream.Write(bytes, 1, 1);

        Assert.AreEqual(string.Empty, afterFirst);
        Assert.AreEqual("é", writer.ToString());
    }

    [TestMethod]
    public void Write_OnceTheReaderHasGone_DropsTheText()
    {
        using WriterWithoutReader writer = new();
        using TextWriterByteStream stream = new(writer);

        stream.Write("a"u8);
        stream.Write("b"u8);

        Assert.AreEqual(2, writer.Attempts);
    }

    [TestMethod]
    public void Write_WithAStreamOfTheProcess_GivesItTheBytesAsTheyAreAndTheWriterNoText()
    {
        using StringWriter writer = new();
        using MemoryStream processStream = new();
        using TextWriterByteStream stream = new(writer, processStream);
        byte[] bytes = [0x00, 0xFF, 0xC3, 0x28, 0x0D, 0x0A, 0xC3];

        stream.Write(bytes, 0, bytes.Length);

        CollectionAssert.AreEqual(bytes, processStream.ToArray());
        Assert.AreEqual(string.Empty, writer.ToString());
    }

    [TestMethod]
    public void Write_WithAStreamOfTheProcess_FlushesTheWriterBeforeTheBytes()
    {
        using MemoryStream processStream = new();
        using StreamWriter writer = new(processStream, new UTF8Encoding(false), leaveOpen: true);
        using TextWriterByteStream stream = new(writer, processStream);
        writer.Write("a");

        stream.Write("b"u8);

        CollectionAssert.AreEqual("ab"u8.ToArray(), processStream.ToArray());
    }

    [TestMethod]
    public void Write_OnceTheReaderOfTheProcessStreamHasGone_DropsTheBytes()
    {
        using StreamWithoutReader processStream = new();
        using TextWriterByteStream stream = new(TextWriter.Null, processStream);

        stream.Write("a"u8);
        stream.Write("b"u8);

        Assert.AreEqual(2, processStream.Attempts);
    }

    [TestMethod]
    public void Capabilities_AreWriteOnly()
    {
        using TextWriterByteStream stream = new(TextWriter.Null);

        Assert.IsFalse(stream.CanRead);
        Assert.IsFalse(stream.CanSeek);
        Assert.IsTrue(stream.CanWrite);
    }

    [TestMethod]
    public void UnsupportedMembers_ThrowNotSupported()
    {
        using TextWriterByteStream stream = new(TextWriter.Null);

        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.Read(new byte[1], 0, 1));
        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        _ = Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
    }

    /// <summary>A stream whose reader has gone.</summary>
    private sealed class StreamWithoutReader : MemoryStream
    {
        public int Attempts { get; private set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Attempts++;
            throw new OutputReaderGoneException();
        }
    }

    /// <summary>A writer whose reader has gone.</summary>
    private sealed class WriterWithoutReader : StringWriter
    {
        public int Attempts { get; private set; }

        public override void Write(char[]? buffer)
        {
            Attempts++;
            throw new OutputReaderGoneException();
        }
    }
}
