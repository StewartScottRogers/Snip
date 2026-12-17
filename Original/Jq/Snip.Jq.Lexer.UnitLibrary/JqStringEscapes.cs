using System.Globalization;
using System.Text;

namespace Snip.Jq.Lexer;

/// <summary>
/// Decodes a run of string escapes as jq does, by parsing it as a JSON string (<c>jv_parse</c>), with jv_parse's
/// error messages.
/// </summary>
internal static class JqStringEscapes
{
    private const string InvalidEscape = "Invalid escape";
    private const string InvalidUnicodeEscape = "Invalid \\uXXXX escape";
    private const string InvalidUnicodeCharacters = "Invalid characters in \\uXXXX escape";
    private const string InvalidSurrogatePair = "Invalid \\uXXXX\\uXXXX surrogate pair escape";

    private static readonly Dictionary<byte, char> SimpleEscapes = new()
    {
        [(byte)'"'] = '"',
        [(byte)'\\'] = '\\',
        [(byte)'/'] = '/',
        [(byte)'b'] = '\b',
        [(byte)'f'] = '\f',
        [(byte)'n'] = '\n',
        [(byte)'r'] = '\r',
        [(byte)'t'] = '\t',
    };

    /// <summary>
    /// Decodes a run of escapes, each starting with a backslash, as the lexer's escape rule matches them.
    /// </summary>
    /// <param name="escapes">The run's bytes.</param>
    /// <returns>The decoded text, or jq's error message when the run cannot be decoded.</returns>
    public static (string? Value, string? Error) Decode(ReadOnlySpan<byte> escapes)
    {
        StringBuilder builder = new();
        int index = 0;
        while (index < escapes.Length)
        {
            string? error = DecodeOne(escapes, ref index, builder);
            if (error is not null)
            {
                return (null, DescribeError(error, escapes));
            }
        }

        return (builder.ToString(), null);
    }

    private static string? DecodeOne(ReadOnlySpan<byte> escapes, ref int index, StringBuilder builder)
    {
        byte escaped = escapes[index + 1];
        index += 2;
        if (escaped == (byte)'u')
        {
            return DecodeUnicode(escapes, ref index, builder);
        }

        if (!SimpleEscapes.TryGetValue(escaped, out char decoded))
        {
            return InvalidEscape;
        }

        builder.Append(decoded);
        return null;
    }

    private static string? DecodeUnicode(ReadOnlySpan<byte> escapes, ref int index, StringBuilder builder)
    {
        if (index + 4 > escapes.Length)
        {
            return InvalidUnicodeEscape;
        }

        if (!TryParseHex4(escapes.Slice(index, 4), out int codePoint))
        {
            return InvalidUnicodeCharacters;
        }

        index += 4;
        return AppendCodePoint(escapes, ref index, codePoint, builder);
    }

    private static string? AppendCodePoint(ReadOnlySpan<byte> escapes, ref int index, int codePoint, StringBuilder builder)
    {
        if (codePoint is < 0xD800 or > 0xDBFF)
        {
            builder.Append(char.ConvertFromUtf32(IsLowSurrogate(codePoint) ? 0xFFFD : codePoint));
            return null;
        }

        if (!TryParseLowSurrogate(escapes, index, out int low))
        {
            return InvalidSurrogatePair;
        }

        index += 6;
        builder.Append(char.ConvertFromUtf32(0x10000 + (((codePoint - 0xD800) << 10) | (low - 0xDC00))));
        return null;
    }

    private static bool IsLowSurrogate(int value) => value is >= 0xDC00 and <= 0xDFFF;

    private static bool TryParseLowSurrogate(ReadOnlySpan<byte> escapes, int index, out int low)
    {
        low = 0;
        return index + 6 <= escapes.Length
            && escapes[index] == (byte)'\\'
            && escapes[index + 1] == (byte)'u'
            && TryParseHex4(escapes.Slice(index + 2, 4), out low)
            && IsLowSurrogate(low);
    }

    private static bool TryParseHex4(ReadOnlySpan<byte> digits, out int value)
    {
        return int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
    }

    private static string DescribeError(string error, ReadOnlySpan<byte> escapes)
    {
        string wrapped = "\"" + Encoding.UTF8.GetString(escapes) + "\"";
        int byteLength = escapes.Length + 2;
        int lastLineFeed = escapes.LastIndexOf((byte)'\n');
        int line = 1 + escapes.Count((byte)'\n');
        int column = lastLineFeed < 0 ? byteLength : byteLength - (lastLineFeed + 2);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{error} at line {line}, column {column} (while parsing '{wrapped}')");
    }
}
