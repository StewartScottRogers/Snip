using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Turns one input line into text as bat 0.27.0's <c>decode_line</c> does: UTF-16 decoded with its byte order
/// mark removed, everything else read as UTF-8 with each malformed sequence replaced by U+FFFD and a
/// leading U+FEFF dropped from line 1.
/// </summary>
public static class LineDecoder
{
    private const char ByteOrderMark = '\uFEFF';

    /// <summary>
    /// Decodes <paramref name="line"/>.
    /// </summary>
    /// <param name="contentType">The input's content type.</param>
    /// <param name="lineNumber">The line's 1-based number.</param>
    /// <param name="line">The line's bytes, line ending included.</param>
    /// <returns>The line's text.</returns>
    public static string Decode(ContentType? contentType, int lineNumber, ReadOnlySpan<byte> line)
    {
        return contentType switch
        {
            ContentType.Utf16LittleEndian => Encoding.Unicode.GetString(WithoutMark(line, [0xFF, 0xFE])),
            ContentType.Utf16BigEndian => Encoding.BigEndianUnicode.GetString(WithoutMark(line, [0xFE, 0xFF])),
            _ => DecodeUtf8(lineNumber, line),
        };
    }

    private static ReadOnlySpan<byte> WithoutMark(ReadOnlySpan<byte> line, ReadOnlySpan<byte> mark)
    {
        return line.StartsWith(mark) ? line[mark.Length..] : line;
    }

    private static string DecodeUtf8(int lineNumber, ReadOnlySpan<byte> line)
    {
        string text = Encoding.UTF8.GetString(line);
        return lineNumber == 1 && text.StartsWith(ByteOrderMark) ? text[1..] : text;
    }
}
