using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Turns the input into the bytes searched: cut at <c>--max-bytes</c>, a byte-order mark sniffed and stripped, and text in another encoding transcoded to UTF-8.</summary>
internal static class SearchInput
{
    /// <summary>Opens the bytes to search.</summary>
    /// <param name="input">The file or stream; it is left open.</param>
    /// <param name="options">The encoding <c>-E</c> names, the most bytes read, and what to do before each read.</param>
    /// <param name="terminator">The byte that ends a line, when the first line is to be had before more is read: ripgrep then takes the first three bytes, which it sniffs for a mark, as a read of their own if a line ends in them, also under <c>-E none</c>. Null when the read boundaries say nothing.</param>
    /// <returns>The UTF-8 (or raw) bytes to search.</returns>
    internal static Stream Open(Stream input, SearcherOptions options, byte? terminator)
    {
        RawInputStream raw = new(input, options.MaxBytes, options.BeforeRead);
        byte[] head = raw.ReadUpTo(3);
        (int markLength, Encoding? marked) = options.Encoding.SniffsByteOrderMark ? ByteOrderMark(head) : (0, null);
        Encoding? from = marked ?? options.Encoding.Encoding;
        byte[] text = head[markLength..];
        if (from is not null)
        {
            raw.GiveBack(text, asOneRead: true);
            return new TranscodingStream(raw, from);
        }

        raw.GiveBack(text, asOneRead: terminator is byte end && text.Contains(end));
        return raw;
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
}
