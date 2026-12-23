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
