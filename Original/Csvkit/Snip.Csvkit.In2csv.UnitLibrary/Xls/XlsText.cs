using System.Text;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>The strings in BIFF records: xlrd 2.0.2's <c>unpack_string</c> and <c>unpack_unicode</c> (<c>biffh.py</c>), and Python's codecs by the names xlrd uses.</summary>
internal static class XlsText
{
    /// <summary>The codec of an uncompressed BIFF8 string.</summary>
    public const string Utf16 = "utf_16_le";

    /// <summary>The codec of a compressed BIFF8 string.</summary>
    public const string Latin1 = "latin_1";

    /// <summary>Python's Macintosh codecs, as the Windows code pages <see cref="PythonCodecs"/> knows them by.</summary>
    private static readonly Dictionary<string, string> MacintoshCodecs = new(StringComparer.Ordinal)
    {
        ["mac_roman"] = "cp10000",
        ["mac_greek"] = "cp10006",
        ["mac_cyrillic"] = "cp10007",
        ["mac_latin2"] = "cp10029",
        ["mac_iceland"] = "cp10079",
        ["mac_turkish"] = "cp10081",
    };

    /// <summary><c>unicode(data, encoding)</c>.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="encoding">Python's name for the codec.</param>
    /// <returns>The text.</returns>
    /// <exception cref="Agate.Csv.PythonException"><c>LookupError</c> for a codec Python does not know.</exception>
    /// <exception cref="DecoderFallbackException">The bytes are not valid in the codec.</exception>
    public static string Decode(ReadOnlySpan<byte> data, string encoding) =>
        PythonCodecs.Decode(data.ToArray(), MacintoshCodecs.GetValueOrDefault(encoding, encoding));

    /// <summary>A string's length field, of one or two bytes.</summary>
    /// <param name="data">The record's data.</param>
    /// <param name="position">The field's position.</param>
    /// <param name="lengthSize">1 or 2.</param>
    /// <returns>The length in characters.</returns>
    public static int Length(byte[] data, int position, int lengthSize) =>
        lengthSize == 1 ? XlsBytes.Fields(data, position, 1)[0] : XlsBytes.UInt16(data, position);

    /// <summary><c>unpack_string_update_pos</c>: a string before BIFF8, one byte to a character of its length.</summary>
    /// <param name="data">The record's data.</param>
    /// <param name="position">Where the length is.</param>
    /// <param name="encoding">The workbook's codec.</param>
    /// <param name="lengthSize">The length field's size, 1 or 2.</param>
    /// <returns>The text and the position after it.</returns>
    public static (string Text, int End) UnpackString(byte[] data, int position, string encoding, int lengthSize)
    {
        int length = Length(data, position, lengthSize);
        int start = position + lengthSize;
        return (Decode(XlsBytes.Slice(data, start, length), encoding), start + length);
    }

    /// <summary><c>unpack_unicode</c>: a BIFF8 string, an empty one read without its options byte.</summary>
    /// <param name="data">The record's data.</param>
    /// <param name="position">Where the length is.</param>
    /// <param name="lengthSize">The length field's size, 1 or 2.</param>
    /// <returns>The text.</returns>
    public static string UnpackUnicode(byte[] data, int position, int lengthSize) =>
        Length(data, position, lengthSize) == 0 ? string.Empty : UnpackUnicodeWithEnd(data, position, lengthSize, checkSizes: false).Text;

    /// <summary><c>unpack_unicode_update_pos</c>: a BIFF8 string and where its formatting runs and phonetic text end.</summary>
    /// <param name="data">The record's data.</param>
    /// <param name="position">Where the length is.</param>
    /// <returns>The text and the position after it, before the start when its phonetic size is negative.</returns>
    public static (string Text, long End) UnpackUnicodeWithEnd(byte[] data, int position)
    {
        int start = position + 2;
        return Length(data, position, 2) == 0 && start >= data.Length
            ? (string.Empty, start)
            : UnpackUnicodeWithEnd(data, position, 2, checkSizes: true);
    }

    private static (string Text, long End) UnpackUnicodeWithEnd(byte[] data, int position, int lengthSize, bool checkSizes)
    {
        int length = Length(data, position, lengthSize);
        int start = position + lengthSize;
        byte options = XlsBytes.At(data, start++);
        (int trailing, int sizes) = ReadTrailingSizes(data, start, options, checkSizes);
        start += sizes;
        bool isWide = (options & 1) != 0;
        int size = isWide ? length * 2 : length;
        return (Decode(XlsBytes.Slice(data, start, size), isWide ? Utf16 : Latin1), (long)start + size + trailing);
    }

    /// <summary>The run count and phonetic size before the characters; <c>unpack_unicode</c> only steps over them.</summary>
    private static (int Trailing, int Sizes) ReadTrailingSizes(byte[] data, int start, byte options, bool checkSizes)
    {
        int runBytes = (options & 8) != 0 ? 2 : 0;
        int phoneticBytes = (options & 4) != 0 ? 4 : 0;
        if (!checkSizes)
        {
            return (0, runBytes + phoneticBytes);
        }

        int trailing = runBytes == 0 ? 0 : 4 * XlsBytes.UInt16(data, start);
        trailing += phoneticBytes == 0 ? 0 : XlsBytes.Int32(data, start + runBytes);
        return (trailing, runBytes + phoneticBytes);
    }
}
