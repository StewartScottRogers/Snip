using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Turns the input into the bytes searched: cut at <c>--max-bytes</c>, a byte-order mark sniffed and stripped, and text in another encoding transcoded to UTF-8.</summary>
internal static class SearchInput
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Opens the bytes to search.</summary>
    /// <param name="input">The file or stream; it is left open.</param>
    /// <param name="encoding">The encoding <c>-E</c> names.</param>
    /// <param name="maxBytes">The most bytes read; null for no limit.</param>
    /// <param name="terminator">The byte that ends a line, when the first line is to be had before more is read: ripgrep then takes the three bytes it sniffs for a mark as a read of their own if a line ends in them. Null when the read boundaries say nothing.</param>
    /// <returns>The UTF-8 (or raw) bytes to search.</returns>
    internal static Stream Open(Stream input, SearchEncoding encoding, long? maxBytes, byte? terminator)
    {
        RawInputStream raw = new(input, maxBytes);
        if (!encoding.SniffsByteOrderMark)
        {
            return raw;
        }

        byte[] head = raw.ReadUpTo(3);
        (int markLength, Encoding? marked) = ByteOrderMark(head);
        Encoding? from = markLength > 0 ? marked : encoding.Encoding;
        byte[] text = head[markLength..];
        raw.GiveBack(text, asOneRead: from is null && terminator is byte end && text.Contains(end));
        return Transcode(raw, from);
    }

    private static (int Length, Encoding? Encoding) ByteOrderMark(byte[] head)
    {
        ReadOnlySpan<byte> bytes = head;
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
        {
            return (3, null);
        }

        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
        {
            return (2, new UnicodeEncoding(bigEndian: false, byteOrderMark: false));
        }

        return bytes.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]) ? (2, new UnicodeEncoding(bigEndian: true, byteOrderMark: false)) : (0, null);
    }

    private static Stream Transcode(RawInputStream raw, Encoding? from) =>
        from is null ? raw : Encoding.CreateTranscodingStream(raw, from, Utf8, leaveOpen: true);
}
