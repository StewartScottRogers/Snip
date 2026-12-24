namespace Snip.Miller;

[TestClass]
public sealed class GoReadErrorStreamTests
{
    [TestMethod]
    public void Read_FileFails_ThrowsGosReadErrorWithTheNameAsGiven()
    {
        FailingFile file = new();
        using GoReadErrorStream stream = new(file, "x.csv", exception => exception.Message);

        Assert.AreEqual("read x.csv: input/output error", Assert.ThrowsExactly<IOException>(() => stream.ReadByte()).Message);
    }

    [TestMethod]
    public void Stream_OnlyReadsForwardAndClosesTheFile()
    {
        MemoryStream file = new([1, 2]);
        GoReadErrorStream stream = new(file, "x", _ => string.Empty);

        stream.Flush();
        Assert.AreEqual((1, 2, -1), (stream.ReadByte(), stream.ReadByte(), stream.ReadByte()));
        Assert.AreEqual((true, false, false), (stream.CanRead, stream.CanSeek, stream.CanWrite));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([], 0, 0));
        stream.Dispose();
        Assert.IsFalse(file.CanRead);
    }

    private sealed class FailingFile : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("input/output error");
    }
}
