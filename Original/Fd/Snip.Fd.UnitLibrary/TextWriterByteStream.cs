using System.Text;
using Snip.StandardStreams;

namespace Snip.Fd;

/// <summary>
/// A write-only stream that carries a child process's output to a host's writer (ADR-0025). Where the writer is over a stream of this
/// process, the bytes go to that stream as they are (ADR-0474). Otherwise they are decoded as UTF-8 and the text is written to the
/// writer, a sequence split across two writes being decoded whole once its last byte arrives.
/// Once the program reading the output has gone what is written is dropped, so that the commands still to come run, as fd runs them.
/// </summary>
/// <param name="writer">The run's standard output or error.</param>
/// <param name="processStream">The stream of this process under <paramref name="writer"/>, or <see langword="null"/> when only text can be given to it.</param>
internal sealed class TextWriterByteStream(TextWriter writer, Stream? processStream = null) : Stream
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
        try
        {
            if (processStream is null)
            {
                WriteDecoded(buffer);
            }
            else
            {
                writer.Flush();
                processStream.Write(buffer);
            }
        }
        catch (OutputReaderGoneException)
        {
            // Nobody is left to read it.
        }
    }

    private void WriteDecoded(ReadOnlySpan<byte> buffer)
    {
        char[] text = new char[decoder.GetCharCount(buffer, false)];
        _ = decoder.GetChars(buffer, text, false);
        writer.Write(text);
    }
}
