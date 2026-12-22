using Snip.Fzf.Terminal.Platform.Unix;

namespace Snip.Fzf.Terminal.UnitTests.Platform.Unix;

[TestClass]
public sealed class DescriptorStreamTests
{
    [TestMethod]
    public async Task WriteAsync_TakenInParts_WritesEveryByteInOrder()
    {
        FakeDescriptor descriptor = new(3, 0, 1, 2);
        await using DescriptorStream stream = new(descriptor);

        await stream.WriteAsync("abcdef"u8.ToArray());
        await stream.FlushAsync();

        Assert.AreSequenceEqual("abcdef"u8.ToArray(), descriptor.Written);
        Assert.AreEqual(4, descriptor.Writes);
    }

    [TestMethod]
    public void Write_PartOfAnArray_WritesThatPart()
    {
        FakeDescriptor descriptor = new(2);
        using DescriptorStream stream = new(descriptor);

        stream.Write("abcd"u8.ToArray(), 1, 2);

        Assert.AreSequenceEqual("bc"u8.ToArray(), descriptor.Written);
    }

    // The finder writes its empty selection when it is aborted.
    [TestMethod]
    public void Write_Nothing_DoesNotTouchTheDescriptor()
    {
        FakeDescriptor descriptor = new();
        using DescriptorStream stream = new(descriptor);

        stream.Write([]);

        Assert.AreEqual(0, descriptor.Writes);
    }

    [TestMethod]
    public void Stream_OnlyWrites()
    {
        using DescriptorStream stream = new(new FakeDescriptor());

        Assert.IsTrue(stream.CanWrite);
        Assert.IsFalse(stream.CanRead);
        Assert.IsFalse(stream.CanSeek);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Read(new byte[1], 0, 1));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
    }

    /// <summary>Takes as many bytes at each write as it is told.</summary>
    private sealed class FakeDescriptor(params int[] taken) : IDescriptorWriter
    {
        public List<byte> Written { get; } = [];

        public int Writes { get; private set; }

        public int Write(ReadOnlySpan<byte> bytes)
        {
            int count = taken[Writes++];
            Written.AddRange(bytes[..count]);
            return count;
        }
    }
}
