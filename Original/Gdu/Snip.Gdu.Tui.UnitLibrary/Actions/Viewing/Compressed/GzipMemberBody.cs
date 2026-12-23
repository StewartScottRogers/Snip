using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>
/// The compressed body of one gzip member, given to the inflater byte by byte. An inflater does not say how much of a
/// longer block it used; of one byte at a time it has used all when it is finished, so what follows is found exactly.
/// </summary>
/// <param name="input">The file, at the start of the body.</param>
internal sealed class GzipMemberBody(CompressedInput input) : Stream
{
    /// <summary>Gets a value indicating whether more was asked for than the file holds.</summary>
    public bool HasRunOut { get; private set; }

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
    public override int Read(byte[] buffer, int offset, int count)
    {
        HasRunOut = input.IsAtEnd;
        if (HasRunOut)
        {
            return 0;
        }

        buffer[offset] = input.ReadByte();
        return 1;
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
