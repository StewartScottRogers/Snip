namespace Snip.Ripgrep.Searcher.Search;

/// <summary>A read-only view of the input that stops after <c>--max-bytes</c> bytes and can give back the bytes read to sniff a byte-order mark.</summary>
/// <param name="inner">The file or stream searched; it is never disposed here.</param>
/// <param name="maxBytes">The most bytes read from <paramref name="inner"/>; null for no limit.</param>
internal sealed class RawInputStream(Stream inner, long? maxBytes) : Stream
{
    private long remaining = maxBytes ?? long.MaxValue;
    private byte[] givenBack = [];
    private int givenBackOffset;
    private bool givesBackAlone;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Reads up to <paramref name="count"/> bytes, fewer only at the end of the input.</summary>
    /// <param name="count">How many bytes to read.</param>
    /// <returns>The bytes read.</returns>
    public byte[] ReadUpTo(int count)
    {
        byte[] head = new byte[count];
        int filled = 0;
        int read;
        while (filled < count && (read = Read(head.AsSpan(filled))) > 0)
        {
            filled += read;
        }

        return head[..filled];
    }

    /// <summary>Makes <paramref name="bytes"/> the next bytes read.</summary>
    /// <param name="bytes">The bytes to read again.</param>
    /// <param name="asOneRead">Whether a read returns them alone, rather than wait for the bytes after them.</param>
    public void GiveBack(byte[] bytes, bool asOneRead)
    {
        givenBack = bytes;
        givesBackAlone = asOneRead;
        givenBackOffset = 0;
    }

    public override int Read(Span<byte> buffer)
    {
        int copied = Math.Min(buffer.Length, givenBack.Length - givenBackOffset);
        givenBack.AsSpan(givenBackOffset, copied).CopyTo(buffer);
        givenBackOffset += copied;
        if (copied > 0 && givesBackAlone)
        {
            return copied;
        }

        int wanted = (int)Math.Min(buffer.Length - copied, remaining);
        int read = wanted == 0 ? 0 : inner.Read(buffer.Slice(copied, wanted));
        remaining -= read;
        return copied + read;
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
