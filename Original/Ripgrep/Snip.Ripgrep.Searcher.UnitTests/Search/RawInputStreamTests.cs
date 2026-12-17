namespace Snip.Ripgrep.Searcher.Search;

[TestClass]
public sealed class RawInputStreamTests
{
    [TestMethod]
    public void Capabilities_ReadOnlyAndForwardOnly()
    {
        using RawInputStream stream = new(new MemoryStream(), null);

        Assert.IsTrue(stream.CanRead);
        Assert.IsFalse(stream.CanSeek);
        Assert.IsFalse(stream.CanWrite);
    }

    [TestMethod]
    public void UnsupportedMembers_ThrowNotSupported()
    {
        using RawInputStream stream = new(new MemoryStream(), null);

        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Write([1], 0, 1));
    }

    [TestMethod]
    public void Flush_DoesNothing()
    {
        using RawInputStream stream = new(new MemoryStream([1]), null);

        stream.Flush();

        Assert.AreEqual(1, stream.ReadByte());
    }

    [TestMethod]
    public void Read_AfterGiveBack_ReadsGivenBackBytesWithTheRestUpToTheLimit()
    {
        using RawInputStream stream = new(new MemoryStream([1, 2, 3, 4, 5]), 4);
        byte[] head = stream.ReadUpTo(3);
        stream.GiveBack(head.AsSpan(1));
        byte[] buffer = new byte[8];

        int first = stream.Read(buffer, 0, 1);
        int second = stream.Read(buffer, 1, 7);
        int third = stream.Read(buffer, 3, 5);

        Assert.AreEqual((1, 2, 0), (first, second, third));
        CollectionAssert.AreEqual(new byte[] { 2, 3, 4 }, buffer[..3]);
    }
}
