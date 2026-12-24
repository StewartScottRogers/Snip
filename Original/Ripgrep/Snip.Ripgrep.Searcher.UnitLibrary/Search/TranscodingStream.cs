using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Reads text in another encoding as UTF-8. Each read gives what one 8 KiB read of the input decodes to, as ripgrep's decoder does, which
/// decides how much is searched before a NUL byte is found (ADR-0340). Bytes that cannot be decoded become U+FFFD.
/// </summary>
/// <param name="input">The text; it is left open.</param>
/// <param name="encoding">Its encoding.</param>
internal sealed class TranscodingStream(Stream input, Encoding encoding) : ForwardOnlyStream
{
    private const int BytesPerRead = 8 * 1024;

    private readonly Decoder decoder = encoding.GetDecoder();
    private readonly Encoder encoder = Encoding.UTF8.GetEncoder();
    private readonly byte[] encoded = new byte[BytesPerRead];
    private readonly char[] text = new char[encoding.GetMaxCharCount(BytesPerRead)];
    private readonly byte[] decoded = new byte[Encoding.UTF8.GetMaxByteCount(encoding.GetMaxCharCount(BytesPerRead))];
    private int start;
    private int end;
    private bool hasEnded;

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        // A read can end inside a character and give nothing yet.
        while (start == end && !hasEnded)
        {
            Decode(input.Read(encoded));
        }

        int copied = Math.Min(buffer.Length, end - start);
        decoded.AsSpan(start, copied).CopyTo(buffer);
        start += copied;
        return copied;
    }

    private void Decode(int read)
    {
        hasEnded = read == 0;
        int length = decoder.GetChars(encoded.AsSpan(0, read), text, flush: hasEnded);

        // Whatever is left incomplete at the end is one error, also half a surrogate pair followed by half a code unit.
        length = hasEnded ? Math.Min(length, 1) : length;
        start = 0;
        end = encoder.GetBytes(text.AsSpan(0, length), decoded, flush: hasEnded);
    }
}
