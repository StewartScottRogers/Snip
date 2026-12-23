using System.Text;

namespace Snip.Ripgrep;

/// <summary>Reads a text reader's text as UTF-8 bytes, for a run whose input is a console or a string rather than a byte stream. A read returns what one read of the text gives, so that a typed line is searched when it is entered.</summary>
/// <param name="reader">The text reader; it is left open.</param>
internal sealed class Utf8ReaderStream(TextReader reader) : Stream
{
    private const int CharactersPerRead = 16 * 1024;

    private readonly Encoder encoder = Encoding.UTF8.GetEncoder();
    private readonly char[] text = new char[CharactersPerRead];
    private readonly byte[] bytes = new byte[Encoding.UTF8.GetMaxByteCount(CharactersPerRead)];
    private int start;
    private int end;
    private bool hasEnded;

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
        // Text that ends in half a character gives no bytes yet.
        while (start == end && !hasEnded)
        {
            int read = reader.Read(text, 0, text.Length);
            hasEnded = read == 0;
            start = 0;
            end = encoder.GetBytes(text.AsSpan(0, read), bytes, flush: hasEnded);
        }

        int copied = Math.Min(buffer.Length, end - start);
        bytes.AsSpan(start, copied).CopyTo(buffer);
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
