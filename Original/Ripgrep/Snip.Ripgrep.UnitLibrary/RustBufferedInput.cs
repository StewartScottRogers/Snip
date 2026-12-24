namespace Snip.Ripgrep;

/// <summary>
/// Reads standard input in the pieces ripgrep gets it in: Rust buffers it, so a short read fills the buffer, the next read gives no more
/// than what is left there, and only a long read of an empty buffer goes past it (ADR-0340).
/// </summary>
/// <param name="inner">The bytes; left open.</param>
/// <param name="capacity">How many bytes the buffer holds.</param>
internal sealed class RustBufferedInput(Stream inner, int capacity) : Stream
{
    /// <summary>The size of Rust's buffer on Windows.</summary>
    public const int WindowsCapacity = 12 * 1024;

    /// <summary>The size of Rust's buffer elsewhere.</summary>
    public const int UnixCapacity = 8 * 1024;

    private readonly byte[] held = new byte[capacity];
    private int start;
    private int end;

    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => false;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        if (start == end)
        {
            if (buffer.Length >= capacity)
            {
                return inner.Read(buffer);
            }

            start = 0;
            end = inner.Read(held);
        }

        int copied = Math.Min(buffer.Length, end - start);
        held.AsSpan(start, copied).CopyTo(buffer);
        start += copied;
        return copied;
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
