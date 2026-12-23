namespace Snip.Gdu.Tui.Actions.Viewing;

[TestClass]
public sealed class InterruptibleStreamTests
{
    [TestMethod]
    public void Read_OnceLeft_IsCancelled()
    {
        bool isLeft = false;
        using InterruptibleStream stream = new(new MemoryStream([1, 2, 3]), () => isLeft, _ => string.Empty);
        byte[] buffer = new byte[2];

        Assert.AreEqual(2, stream.Read(buffer, 0, 2));
        isLeft = true;

        Assert.ThrowsExactly<OperationCanceledException>(() => stream.Read(buffer, 0, 2));
    }

    [TestMethod]
    public void Read_Refused_SaysWhy()
    {
        using InterruptibleStream stream = new(new FakeViewedFiles.ClosingStream([]) { Failure = new UnauthorizedAccessException("no") }, () => false, failure => $"read f: {failure.Message}");

        Assert.AreEqual("read f: no", Assert.ThrowsExactly<ViewedFileException>(() => stream.ReadByte()).Message);
    }

    [TestMethod]
    public void OtherMembers_AreTheFilesOwnButForWriting()
    {
        using InterruptibleStream stream = new(new MemoryStream([1, 2, 3]), () => false, _ => string.Empty);

        Assert.IsTrue(stream.CanRead && stream.CanSeek);
        Assert.IsFalse(stream.CanWrite);
        Assert.AreEqual(3, stream.Length);
        stream.Position = 1;
        Assert.AreEqual(2, stream.Seek(1, SeekOrigin.Current));
        Assert.AreEqual(2, stream.Position);
        stream.Flush();
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([1], 0, 1));
    }
}
