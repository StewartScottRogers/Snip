using System.Runtime.InteropServices;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>found_string</c>: the bytes between two quotes, unescaped, become a string value.</summary>
internal static class JqStringToken
{
    private const string SimpleEscapes = "\\\"/bftnr";
    private const string SimpleEscapeValues = "\\\"/\b\f\t\n\r";

    public static string? Finish(JqParserState state)
    {
        List<byte> unescaped = new(state.Token.Count);
        string? error = Unescape(CollectionsMarshal.AsSpan(state.Token), unescaped);
        if (error is not null)
        {
            return error;
        }

        error = state.SetValue(new JqString(JqUtf8.Decode(CollectionsMarshal.AsSpan(unescaped))));
        if (error is null)
        {
            state.Token.Clear();
        }

        return error;
    }

    private static string? Unescape(ReadOnlySpan<byte> token, List<byte> output)
    {
        int index = 0;
        while (index < token.Length)
        {
            byte character = token[index++];
            if (character == (byte)'\\')
            {
                string? error = UnescapeOne(token, ref index, output);
                if (error is not null)
                {
                    return error;
                }
            }
            else if (character < 0x20)
            {
                return "Invalid string: control characters from U+0000 through U+001F must be escaped";
            }
            else
            {
                output.Add(character);
            }
        }

        return null;
    }

    /// <remarks>
    /// jv_parse.c also checks for a backslash at the end of the token ("Expected escape character at
    /// end of string"), which its scanner never lets happen: the byte after a backslash, a quote
    /// included, always joins the token. That check is left out.
    /// </remarks>
    private static string? UnescapeOne(ReadOnlySpan<byte> token, ref int index, List<byte> output)
    {
        byte escaped = token[index++];
        int simple = SimpleEscapes.IndexOf((char)escaped, StringComparison.Ordinal);
        if (simple >= 0)
        {
            output.Add((byte)SimpleEscapeValues[simple]);
            return null;
        }

        return escaped == (byte)'u' ? UnescapeUnicode(token, ref index, output) : "Invalid escape";
    }

    private static string? UnescapeUnicode(ReadOnlySpan<byte> token, ref int index, List<byte> output)
    {
        if (index + 4 > token.Length)
        {
            return "Invalid \\uXXXX escape";
        }

        int codePoint = Hex4(token.Slice(index, 4));
        if (codePoint < 0)
        {
            return "Invalid characters in \\uXXXX escape";
        }

        index += 4;
        if (codePoint is >= 0xD800 and <= 0xDBFF)
        {
            int low = LowSurrogate(token[index..]);
            if (low < 0)
            {
                return "Invalid \\uXXXX\\uXXXX surrogate pair escape";
            }

            index += 6;
            codePoint = 0x10000 + (((codePoint - 0xD800) << 10) | (low - 0xDC00));
        }

        JqUtf8.Encode(codePoint, output);
        return null;
    }

    private static int LowSurrogate(ReadOnlySpan<byte> rest)
    {
        if (rest.Length < 6 || rest[0] != (byte)'\\' || rest[1] != (byte)'u')
        {
            return -1;
        }

        int low = Hex4(rest.Slice(2, 4));
        return low is >= 0xDC00 and <= 0xDFFF ? low : -1;
    }

    private static int Hex4(ReadOnlySpan<byte> hex)
    {
        int value = 0;
        foreach (byte digit in hex)
        {
            if (!char.IsAsciiHexDigit((char)digit))
            {
                return -1;
            }

            value = (value << 4) | (char.IsAsciiDigit((char)digit) ? digit - (byte)'0' : (digit | 0x20) - (byte)'a' + 10);
        }

        return value;
    }
}
