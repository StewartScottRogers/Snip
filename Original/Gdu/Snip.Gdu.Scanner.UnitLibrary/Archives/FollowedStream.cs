namespace Snip.Gdu.Scanner.Archives;

/// <summary>Reads some bytes after the end of a stream, as if it held them too, and tells when it does.</summary>
/// <param name="stream">The stream to read first; it stays the caller's to close.</param>
/// <param name="following">The bytes to read after it.</param>
internal sealed class FollowedStream(Stream stream, ReadOnlyMemory<byte> following) : ForwardReadStream
{
    private ReadOnlyMemory<byte> _left = following;

    /// <summary>Gets a value indicating whether the stream's own bytes had run out when more were asked for.</summary>
    public bool IsPastEnd { get; private set; }

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        int read = stream.Read(buffer);
        if (read > 0)
        {
            return read;
        }

        IsPastEnd = true;
        int length = Math.Min(buffer.Length, _left.Length);
        _left.Span[..length].CopyTo(buffer);
        _left = _left[length..];
        return length;
    }
}
