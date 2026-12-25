namespace Snip.Cancellation;

/// <summary>
/// A stream whose reads and writes stop when the run is cancelled. A file is asked for directly, with a look at the cancellation before each
/// read and write. What cannot seek is a pipe, a terminal or another device, where a read or a write may wait for ever:
/// those go through <see cref="CancellableCalls.Call"/>, with a buffer of this stream's own, since one that is left behind still uses it.
/// </summary>
/// <param name="stream">The stream.</param>
/// <param name="calls">The run's calls.</param>
/// <param name="onClose">Told when the stream is closed; <see langword="null"/> when closing this leaves <paramref name="stream"/> open.</param>
internal sealed class CancellableStream(Stream stream, CancellableCalls calls, Action<CancellableStream>? onClose) : Stream
{
    /// <summary>What a pipe has room for on Linux.</summary>
    private const int LargestCall = 65536;

    /// <summary>How long a cancelled run waits for a stream to be closed. It takes a moment, unless something still uses the stream.</summary>
    private static readonly TimeSpan TimeToClose = TimeSpan.FromMilliseconds(500);

    private readonly bool mayWait = !stream.CanSeek;

    private byte[] buffer = [];

    /// <inheritdoc/>
    public override bool CanRead => stream.CanRead;

    /// <inheritdoc/>
    public override bool CanSeek => stream.CanSeek;

    /// <inheritdoc/>
    public override bool CanWrite => stream.CanWrite;

    /// <inheritdoc/>
    public override long Length => stream.Length;

    /// <inheritdoc/>
    public override long Position
    {
        get => stream.Position;
        set => stream.Position = value;
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        if (this.mayWait)
        {
            calls.Call(() =>
            {
                stream.Flush();
                return true;
            });
        }
        else
        {
            stream.Flush();
        }
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => this.Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public override int Read(Span<byte> buffer)
    {
        calls.Cancellation.ThrowIfCancellationRequested();
        if (!this.mayWait)
        {
            return stream.Read(buffer);
        }

        int largest = this.MakeRoom(buffer.Length);
        int count = calls.Call(() => stream.Read(this.buffer, 0, largest));
        this.buffer.AsSpan(0, count).CopyTo(buffer);
        return count;
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => stream.Seek(offset, origin);

    /// <inheritdoc/>
    public override void SetLength(long value) => stream.SetLength(value);

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => this.Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The run was cancelled. Some of the bytes may have been written.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        calls.Cancellation.ThrowIfCancellationRequested();
        if (!this.mayWait)
        {
            stream.Write(buffer);
            return;
        }

        while (!buffer.IsEmpty)
        {
            int count = this.MakeRoom(buffer.Length);
            buffer[..count].CopyTo(this.buffer);
            calls.Call(() =>
            {
                stream.Write(this.buffer, 0, count);
                return true;
            });
            buffer = buffer[count..];
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (onClose is not null)
        {
            onClose(this);
            this.Close(stream);
        }

        base.Dispose(disposing);
    }

    private int MakeRoom(int count)
    {
        int room = Math.Min(count, LargestCall);
        if (this.buffer.Length < room)
        {
            this.buffer = new byte[room];
        }

        return room;
    }

    /// <summary>
    /// Closes the stream. That may wait for ever too: closing writes what the stream still holds, and on Linux it waits for a read that was left
    /// behind. So a cancelled run leaves it behind as well when it takes long.
    /// </summary>
    private void Close(Stream closed)
    {
        if (this.mayWait && calls.Cancellation.IsCancellationRequested)
        {
            Thread closing = new(() => DisposeQuietly(closed)) { IsBackground = true };
            closing.Start();
            closing.Join(TimeToClose);
        }
        else
        {
            closed.Dispose();
        }
    }

    private static void DisposeQuietly(Stream closed)
    {
        try
        {
            closed.Dispose();
        }
        catch (IOException)
        {
            // The program at the other end has gone, and so has the run.
        }
    }
}
