namespace Snip.StandardStreams;

[TestClass]
public sealed class DescriptorStreamTests
{
    [TestMethod]
    public async Task WriteAsync_TakenInParts_WritesEveryByteInOrder()
    {
        FakeDescriptor descriptor = new(3, 0, 1, 2);
        await using DescriptorStream stream = new(descriptor, FileAccess.Write);

        await stream.WriteAsync("abcdef"u8.ToArray());
        await stream.FlushAsync();

        Assert.AreSequenceEqual("abcdef"u8.ToArray(), descriptor.Written);
        Assert.AreEqual(4, descriptor.Calls);
    }

    [TestMethod]
    public void Write_PartOfAnArray_WritesThatPart()
    {
        FakeDescriptor descriptor = new(2);
        using DescriptorStream stream = new(descriptor, FileAccess.Write);

        stream.Write("abcd"u8.ToArray(), 1, 2);

        Assert.AreSequenceEqual("bc"u8.ToArray(), descriptor.Written);
    }

    [TestMethod]
    public void Write_ReaderGoneAndReported_ThrowsAtEveryWrite()
    {
        FakeDescriptor descriptor = new(2) { ReaderGoesAfterCounts = true };
        using DescriptorStream stream = new(descriptor, FileAccess.Write, reportsGoneReader: true);

        Assert.ThrowsExactly<OutputReaderGoneException>(() => stream.Write("abcd"u8));
        Assert.ThrowsExactly<OutputReaderGoneException>(() => stream.Write("ef"u8));
        Assert.AreSequenceEqual("ab"u8.ToArray(), descriptor.Written);
    }

    // As OpenOutput and OpenError open it.
    [TestMethod]
    public void Write_ReaderGoneAndNotReported_DropsTheRest()
    {
        FakeDescriptor descriptor = new(2) { ReaderGoesAfterCounts = true };
        using DescriptorStream stream = new(descriptor, FileAccess.Write);

        stream.Write("abcd"u8);

        Assert.AreSequenceEqual("ab"u8.ToArray(), descriptor.Written);
        Assert.AreEqual(2, descriptor.Calls);
    }

    // As on a full disk.
    [TestMethod]
    public void Write_RefusedAndReported_ThrowsWithTheSystemsWordsAndNumber()
    {
        FakeDescriptor descriptor = new() { FailsWith = new IOException("No space left on device", 28) };
        using DescriptorStream stream = new(descriptor, FileAccess.Write, reportsGoneReader: true);

        OutputWriteFailedException failure = Assert.ThrowsExactly<OutputWriteFailedException>(() => stream.Write("ab"u8));

        Assert.AreEqual("No space left on device", failure.Message);
        Assert.AreEqual(28, failure.HResult);
    }

    [TestMethod]
    public void Write_RefusedAndNotReported_DropsIt()
    {
        FakeDescriptor descriptor = new() { FailsWith = new IOException("No space left on device", 28) };
        using DescriptorStream stream = new(descriptor, FileAccess.Write);

        stream.Write("ab"u8);

        Assert.IsEmpty(descriptor.Written);
    }

    // fzf's finder writes its empty selection when it is aborted.
    [TestMethod]
    public void Write_Nothing_DoesNotTouchTheDescriptor()
    {
        FakeDescriptor descriptor = new();
        using DescriptorStream stream = new(descriptor, FileAccess.Write);

        stream.Write([]);

        Assert.AreEqual(0, descriptor.Calls);
    }

    [TestMethod]
    public void Read_NothingThereAtFirst_AsksAgain()
    {
        FakeDescriptor descriptor = new(null, null, 2);
        using DescriptorStream stream = new(descriptor, FileAccess.Read);
        byte[] buffer = new byte[4];

        int count = stream.Read(buffer, 1, 3);

        Assert.AreEqual(2, count);
        Assert.AreEqual(3, descriptor.Calls);
        Assert.AreSequenceEqual("\0rr\0"u8.ToArray(), buffer);
    }

    [TestMethod]
    public void Read_EndOfInput_ReturnsZeroAtOnce()
    {
        FakeDescriptor descriptor = new(0);
        using DescriptorStream stream = new(descriptor, FileAccess.Read);

        Assert.AreEqual(0, stream.Read(new byte[4]));
        Assert.AreEqual(1, descriptor.Calls);
    }

    [TestMethod]
    public void Read_IntoNothing_DoesNotTouchTheDescriptor()
    {
        FakeDescriptor descriptor = new();
        using DescriptorStream stream = new(descriptor, FileAccess.Read);

        Assert.AreEqual(0, stream.Read([]));
        Assert.AreEqual(0, descriptor.Calls);
    }

    [TestMethod]
    [DataRow(FileAccess.Read)]
    [DataRow(FileAccess.Write)]
    public void Stream_OnlyGoesOneWay(FileAccess access)
    {
        using DescriptorStream stream = new(new FakeDescriptor(1), access);

        Assert.AreEqual(access == FileAccess.Read, stream.CanRead);
        Assert.AreEqual(access == FileAccess.Write, stream.CanWrite);
        Assert.IsFalse(stream.CanSeek);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
        if (access == FileAccess.Read)
        {
            Assert.ThrowsExactly<NotSupportedException>(() => stream.Write(new byte[1], 0, 1));
        }
        else
        {
            Assert.ThrowsExactly<NotSupportedException>(() => stream.Read(new byte[1], 0, 1));
        }
    }
}
