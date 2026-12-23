namespace Snip.Ripgrep.Searching;

/// <summary>Counts the bytes read from the file or stream searched, which the searcher does not tell. It leaves the stream open.</summary>
/// <param name="inner">The file or stream.</param>
/// <param name="beforeRead">What to do before each read, which may wait for ever; null for nothing.</param>
internal sealed class CountingStream(Stream inner, Action? beforeRead = null) : Stream
{
    /// <summary>How many bytes were read.</summary>
    public long BytesRead { get; private set; }

    /// <summary>Whether the first bytes read are a UTF-8 byte-order mark.</summary>
    public bool StartsWithUtf8Mark { get; private set; }

    /// <summary>Whether a read found the end.</summary>
    public bool ReachedEnd { get; private set; }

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
        beforeRead?.Invoke();
        int read = inner.Read(buffer);
        StartsWithUtf8Mark |= BytesRead == 0 && buffer[..read].StartsWith("\uFEFF"u8);
        BytesRead += read;
        ReachedEnd |= read == 0 && buffer.Length > 0;
        return read;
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
