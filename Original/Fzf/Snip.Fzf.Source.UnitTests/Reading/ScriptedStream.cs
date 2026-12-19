using System.Threading.Channels;

namespace Snip.Fzf.Source.Reading;

/// <summary>
/// A read-only stream that hands out bytes in the pieces a test delivers, one piece (or as much of it as the buffer
/// holds) per read; a read waits while no piece is waiting, and returns 0 once <see cref="End"/> has been called.
/// </summary>
internal sealed class ScriptedStream : Stream
{
    private readonly Channel<(Action? BeforeRead, byte[] Bytes)> pieces = Channel.CreateUnbounded<(Action?, byte[])>();
    private readonly CountedSignal waitingReads = new();
    private ReadOnlyMemory<byte> current = ReadOnlyMemory<byte>.Empty;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public static ScriptedStream Ended(params byte[][] pieces)
    {
        ScriptedStream stream = new();
        foreach (byte[] piece in pieces)
        {
            stream.Deliver(piece);
        }

        stream.End();
        return stream;
    }

    public void Deliver(byte[] bytes) => pieces.Writer.TryWrite((null, bytes));

    /// <summary>Delivers <paramref name="bytes"/>, running <paramref name="beforeRead"/> when the read that returns them starts.</summary>
    public void Deliver(Action beforeRead, byte[] bytes) => pieces.Writer.TryWrite((beforeRead, bytes));

    public void End() => pieces.Writer.TryComplete();

    /// <summary>Completes once <paramref name="count"/> reads in all have found no piece waiting and had to wait.</summary>
    public Task WhenReadsHaveWaitedAsync(int count) => waitingReads.WhenReachedAsync(count);

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (current.IsEmpty)
        {
            if (!pieces.Reader.TryPeek(out _))
            {
                waitingReads.Increment();
            }

            if (!await pieces.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return 0;
            }

            pieces.Reader.TryRead(out (Action? BeforeRead, byte[] Bytes) piece);
            piece.BeforeRead?.Invoke();
            current = piece.Bytes;
        }

        int count = Math.Min(buffer.Length, current.Length);
        current[..count].CopyTo(buffer);
        current = current[count..];
        return count;
    }

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
