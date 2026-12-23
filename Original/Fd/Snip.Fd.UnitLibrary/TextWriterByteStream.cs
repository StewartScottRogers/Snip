using System.Text;
using Snip.StandardStreams;

namespace Snip.Fd;

/// <summary>
/// A write-only stream that decodes the bytes written to it as UTF-8 and writes the text to a
/// <see cref="TextWriter"/>, so a child process's output reaches every host's writer (ADR-0025).
/// A sequence split across two writes is decoded whole once its last byte arrives.
/// Once the program reading the writer has gone the text is dropped, so that the commands still to come run, as fd runs them.
/// </summary>
/// <param name="writer">Where the decoded text goes.</param>
internal sealed class TextWriterByteStream(TextWriter writer) : Stream
{
    private readonly Decoder decoder = new UTF8Encoding(false).GetDecoder();

    /// <inheritdoc/>
    public override bool CanRead => false;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => true;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override void Flush() => writer.Flush();

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        char[] text = new char[decoder.GetCharCount(buffer, false)];
        _ = decoder.GetChars(buffer, text, false);
        try
        {
            writer.Write(text);
        }
        catch (OutputReaderGoneException)
        {
            // Nobody is left to read it.
        }
    }
}
