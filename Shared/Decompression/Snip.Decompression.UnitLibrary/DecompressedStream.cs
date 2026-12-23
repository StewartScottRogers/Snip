namespace Snip.Decompression;

/// <summary>
/// Reads decompressed segments, as the decoders give them, as a stream. Data is decompressed only as it is read, so the
/// reader decides how much of a file that decompresses to far more than its size is ever produced.
/// </summary>
/// <param name="segments">The segments, each valid until the next one is asked for.</param>
public sealed class DecompressedStream(IEnumerable<ReadOnlyMemory<byte>> segments) : Stream
{
    private readonly IEnumerator<ReadOnlyMemory<byte>> remaining = segments.GetEnumerator();
    private ReadOnlyMemory<byte> segment;
    private CompressedDataException? failure;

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
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="CompressedDataException">The data is bad. Every later read throws it again, so damaged data never looks like a whole file.</exception>
    public override int Read(Span<byte> buffer)
    {
        if (buffer.IsEmpty || !TryFindSegment())
        {
            return 0;
        }

        int count = Math.Min(buffer.Length, segment.Length);
        segment.Span[..count].CopyTo(buffer);
        segment = segment[count..];
        return count;
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        remaining.Dispose();
        base.Dispose(disposing);
    }

    private bool TryFindSegment()
    {
        if (failure is not null)
        {
            throw failure;
        }

        try
        {
            bool isFound = true;
            while (isFound && segment.IsEmpty)
            {
                isFound = remaining.MoveNext();
                segment = isFound ? remaining.Current : default;
            }

            return isFound;
        }
        catch (CompressedDataException error)
        {
            failure = error;
            throw;
        }
    }
}
