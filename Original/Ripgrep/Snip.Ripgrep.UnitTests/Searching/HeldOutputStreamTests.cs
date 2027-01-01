using Snip.Ripgrep.Options.Flags;
using Snip.StandardStreams;

namespace Snip.Ripgrep.Searching;

[TestClass]
public sealed class HeldOutputStreamTests
{
    private readonly MemoryStream written = new();

    [TestMethod]
    public void Write_MoreThanFits_WritesWhatWasHeldFirst()
    {
        using HeldOutputStream stream = new(written, RipgrepBufferMode.Auto);

        stream.Write(new byte[HeldOutputStream.Capacity - 1]);
        stream.Write([1], 0, 1);
        long full = written.Length;
        stream.Write([2]);
        long overflowed = written.Length;
        stream.Write(new byte[HeldOutputStream.Capacity + 1]);

        Assert.AreEqual((0L, 8192L, (2L * 8192) + 2), (full, overflowed, written.Length));
    }

    [TestMethod]
    public void Write_LineMode_HoldsOnlyWhatFollowsTheLastLineFeed()
    {
        using HeldOutputStream stream = new(written, RipgrepBufferMode.Line);

        stream.Write("a\nb\nc"u8);
        long lines = written.Length;
        stream.Flush();

        Assert.AreEqual((4L, 5L), (lines, written.Length));
    }

    [TestMethod]
    public void SendBeforeWaiting_WritesWhatIsHeldOnce()
    {
        using HeldOutputStream stream = new(written, RipgrepBufferMode.Auto);

        stream.Write(new byte[10]);
        stream.SendBeforeWaiting();
        stream.SendBeforeWaiting();
        long early = written.Length;
        stream.Write(new byte[HeldOutputStream.Capacity]);
        stream.Flush();

        Assert.AreEqual((10L, HeldOutputStream.Capacity + 10L), (early, written.Length));
    }

    [TestMethod]
    public void SendBeforeWaiting_BlockMode_WritesNothing()
    {
        using HeldOutputStream stream = new(written, RipgrepBufferMode.Block);

        stream.Write(new byte[10]);
        stream.SendBeforeWaiting();

        Assert.AreEqual(0L, written.Length);
    }

    [TestMethod]
    public void SendBeforeWaiting_ReaderGone_IsToldWhenRgWouldHaveWritten()
    {
        using HeldOutputStream stream = new(new PipeReadFor(0), RipgrepBufferMode.Auto);
        stream.Write(new byte[10]);

        stream.SendBeforeWaiting();
        stream.SendBeforeWaiting();
        stream.Write(new byte[HeldOutputStream.Capacity - 10]);
        OutputGoneException gone = Assert.ThrowsExactly<OutputGoneException>(() => stream.Write([1]));

        Assert.IsInstanceOfType<IOException>(gone.InnerException);
    }

    [TestMethod]
    public void Write_DiskFull_ThrowsAndKeepsWhatIsHeld()
    {
        using HeldOutputStream stream = new(new FullDisk(), RipgrepBufferMode.Auto);
        stream.Write(new byte[HeldOutputStream.Capacity - 1]);

        stream.SendBeforeWaiting();
        OutputUnwritableException first = Assert.ThrowsExactly<OutputUnwritableException>(() => stream.Write([1, 2]));
        stream.Write([1]);
        OutputUnwritableException second = Assert.ThrowsExactly<OutputUnwritableException>(() => stream.Write([2]));

        Assert.AreEqual((28, 28), (first.Cause.HResult, second.Cause.HResult));
    }

    [TestMethod]
    public void OnlyWrites()
    {
        using HeldOutputStream stream = new(written, RipgrepBufferMode.Block);

        Assert.IsTrue(stream.CanWrite);
        Assert.IsFalse(stream.CanRead);
        Assert.IsFalse(stream.CanSeek);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.ReadByte());
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Length);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Position = 0);
        Assert.ThrowsExactly<NotSupportedException>(() => stream.Seek(0, SeekOrigin.Begin));
        Assert.ThrowsExactly<NotSupportedException>(() => stream.SetLength(0));
    }

    private sealed class FullDisk : MemoryStream
    {
        public override void Write(ReadOnlySpan<byte> buffer) => throw new OutputWriteFailedException("No space left on device", 28);
    }
}
