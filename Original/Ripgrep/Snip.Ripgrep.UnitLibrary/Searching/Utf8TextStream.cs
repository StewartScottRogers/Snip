using System.Text;

namespace Snip.Ripgrep.Searching;

/// <summary>Writes UTF-8 bytes to a text writer, for a run whose output is a console or a string rather than a byte stream. Bytes that are not UTF-8 become U+FFFD.</summary>
/// <param name="writer">The text writer; it is left open.</param>
internal sealed class Utf8TextStream(TextWriter writer) : Stream
{
    private readonly Decoder decoder = Encoding.UTF8.GetDecoder();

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

    /// <summary>The stream a run's output is written to: the bytes under a <see cref="StreamWriter"/>, or any other writer's text.</summary>
    /// <param name="output">The run's standard output.</param>
    public static Stream For(TextWriter output) => output is StreamWriter { BaseStream: Stream bytes } ? bytes : new Utf8TextStream(output);

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        char[] text = new char[decoder.GetCharCount(buffer, flush: false)];
        decoder.GetChars(buffer, text, flush: false);
        writer.Write(text);
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Flush() => writer.Flush();

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();
}
