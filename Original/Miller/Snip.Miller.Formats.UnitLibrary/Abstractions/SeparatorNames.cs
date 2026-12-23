using System.Buffers;
using System.Globalization;
using System.Text;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Turns a separator flag's argument into the separator text, as Miller does: a name such as <c>comma</c> or <c>tab</c>, else the argument with backslash escapes such as <c>\t</c> decoded.</summary>
public static class SeparatorNames
{
    // A byte that is no part of a valid UTF-8 character is held as the lone surrogate this far above it (U+DC80 to U+DCFF).
    private const int LoneByteOffset = 0xDC00;

    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["ascii_esc"] = "\u001b",
        ["ascii_etx"] = "\u0003",
        ["ascii_fs"] = "\u001c",
        ["ascii_gs"] = "\u001d",
        ["ascii_null"] = "\0",
        ["ascii_rs"] = "\u001e",
        ["ascii_soh"] = "\u0001",
        ["ascii_stx"] = "\u0002",
        ["ascii_us"] = "\u001f",
        ["asv_fs"] = "\u001f",
        ["asv_rs"] = "\u001e",
        ["colon"] = ":",
        ["comma"] = ",",
        ["cr"] = "\r",
        ["crcr"] = "\r\r",
        ["crlf"] = "\r\n",
        ["crlfcrlf"] = "\r\n\r\n",
        ["equals"] = "=",
        ["lf"] = "\n",
        ["lflf"] = "\n\n",
        ["newline"] = "\n",
        ["pipe"] = "|",
        ["semicolon"] = ";",
        ["slash"] = "/",
        ["space"] = " ",
        ["tab"] = "\t",
        ["usv_fs"] = "\u241f",
        ["usv_rs"] = "\u241e",
    };

    private static readonly Dictionary<string, string> RegexNames = new(StringComparer.Ordinal)
    {
        ["spaces"] = "( )+",
        ["tabs"] = "(\t)+",
        ["whitespace"] = "([ \t])+",
    };

    private static readonly Dictionary<char, char> SimpleEscapes = new()
    {
        ['a'] = '\a',
        ['b'] = '\b',
        ['f'] = '\f',
        ['n'] = '\n',
        ['r'] = '\r',
        ['t'] = '\t',
        ['v'] = '\v',
        ['\\'] = '\\',
        ['"'] = '"',
    };

    /// <summary>Gets the regular expression Miller's <c>whitespace</c> name stands for: runs of spaces and tabs.</summary>
    public static string WhitespaceRegex => RegexNames["whitespace"];

    /// <summary>Resolves the argument of <c>--ifs</c>, <c>--ips</c>, <c>--irs</c>, <c>--ofs</c>, <c>--ops</c>, <c>--ors</c> and their <c>--fs</c>, <c>--ps</c>, <c>--rs</c> forms.</summary>
    /// <param name="argument">The flag's argument.</param>
    /// <returns>The separator text: the named separator, else the argument with each escape decoded (<c>\t</c>, <c>\n</c>, <c>\xHH</c>, <c>\uHHHH</c>, octal <c>\ooo</c> and the rest); a backslash that starts no escape stays as it is. <c>\xHH</c> and <c>\ooo</c> give bytes, so <c>\xe2\x90\x9f</c> is U+241F; a byte that is no part of valid UTF-8 is held as a lone surrogate, U+DC80 for 0x80 to U+DCFF for 0xFF.</returns>
    public static string Resolve(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        return Names.TryGetValue(argument, out string? named) ? named : DecodeEscapes(argument);
    }

    /// <summary>Resolves the argument of <c>--ifs-regex</c> and <c>--ips-regex</c>: <c>spaces</c>, <c>tabs</c> and <c>whitespace</c> name runs of those characters; any other argument is the regular expression itself.</summary>
    /// <param name="argument">The flag's argument.</param>
    /// <returns>The regular expression.</returns>
    public static string ResolveRegex(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        return RegexNames.TryGetValue(argument, out string? named) ? named : argument;
    }

    /// <summary>Gets the character CSV uses for a separator of exactly one byte, as Miller counts it: the byte's value is the character's code point, so <c>\xe9</c> gives U+00E9, while U+00E9 itself is two bytes and gives none.</summary>
    /// <param name="separator">The separator, as <see cref="Resolve"/> gives it.</param>
    /// <returns>The character, or <see langword="null"/> when the separator is not one byte.</returns>
    internal static char? OneByteCharacter(string separator)
    {
        if (separator.Length != 1)
        {
            return null;
        }

        char character = separator[0];
        return character switch
        {
            <= '\u007f' => character,
            >= '\udc80' and <= '\udcff' => (char)(character - LoneByteOffset),
            _ => null,
        };
    }

    /// <summary>Decodes each backslash escape Miller knows; a backslash that starts no escape it knows stays as it is. It works on UTF-8 bytes, one character each, because <c>\xHH</c> and <c>\ooo</c> give bytes that only together may name a character.</summary>
    private static string DecodeEscapes(string argument)
    {
        string text = ToByteText(argument);
        StringBuilder decoded = new(text.Length);
        int index = 0;
        while (index < text.Length)
        {
            int consumed = text[index] == '\\' ? DecodeEscape(text, index + 1, decoded) : 0;
            if (consumed == 0)
            {
                decoded.Append(text[index]);
                index++;
                continue;
            }

            index += consumed + 1;
        }

        return FromByteText(decoded.ToString());
    }

    /// <summary>Gives the text's UTF-8 bytes as one character each.</summary>
    private static string ToByteText(string text) => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));

    /// <summary>Reads bytes held as one character each as UTF-8; a byte that is no part of a valid character becomes the lone surrogate <see cref="LoneByteOffset"/> above it.</summary>
    private static string FromByteText(string byteText)
    {
        ReadOnlySpan<byte> bytes = Encoding.Latin1.GetBytes(byteText);
        StringBuilder text = new(bytes.Length);
        while (!bytes.IsEmpty)
        {
            if (Rune.DecodeFromUtf8(bytes, out Rune character, out int length) == OperationStatus.Done)
            {
                text.Append(character.ToString());
            }
            else
            {
                length = 1;
                text.Append((char)(bytes[0] + LoneByteOffset));
            }

            bytes = bytes[length..];
        }

        return text.ToString();
    }

    /// <summary>Decodes the escape whose letter is at <paramref name="start"/>, returning how many characters it used after the backslash, or 0 when it is not one Miller knows.</summary>
    private static int DecodeEscape(string text, int start, StringBuilder decoded)
    {
        if (start >= text.Length)
        {
            return 0;
        }

        char letter = text[start];
        if (SimpleEscapes.TryGetValue(letter, out char simple))
        {
            decoded.Append(simple);
            return 1;
        }

        return letter switch
        {
            'x' or 'X' => CountLetter(DecodeByte(text, start + 1, 2, 16, decoded)),
            'u' => CountLetter(DecodeCodePoint(text, start + 1, 4, decoded)),
            'U' => CountLetter(DecodeCodePoint(text, start + 1, 8, decoded)),
            >= '0' and <= '7' => DecodeByte(text, start, 3, 8, decoded),
            _ => 0,
        };
    }

    /// <summary>Decodes exactly <paramref name="digits"/> digits in <paramref name="radix"/> at <paramref name="start"/> as one byte, returning how many digits it used, or 0 when they are not all there.</summary>
    private static int DecodeByte(string text, int start, int digits, int radix, StringBuilder decoded)
    {
        int value = ParseDigits(text, start, digits, radix);
        if (value < 0)
        {
            return 0;
        }

        decoded.Append((char)value);
        return digits;
    }

    /// <summary>Decodes exactly <paramref name="digits"/> hexadecimal digits at <paramref name="start"/> as a code point, returning how many digits it used, or 0 when they are not all there or name no character.</summary>
    private static int DecodeCodePoint(string text, int start, int digits, StringBuilder decoded)
    {
        int value = ParseDigits(text, start, digits, 16);
        if (!Rune.IsValid(value))
        {
            return 0;
        }

        decoded.Append(ToByteText(char.ConvertFromUtf32(value)));
        return digits;
    }

    /// <summary>Parses exactly <paramref name="digits"/> digits, or gives -1 when they are not all there. An octal number keeps its low byte, as Miller does.</summary>
    private static int ParseDigits(string text, int start, int digits, int radix)
    {
        if (start + digits > text.Length)
        {
            return -1;
        }

        int value = 0;
        for (int offset = 0; offset < digits; offset++)
        {
            int digit = DigitValue(text[start + offset]);
            if ((uint)digit >= (uint)radix)
            {
                return -1;
            }

            value = (value * radix) + digit;
        }

        return radix == 8 ? value & 0xFF : value;
    }

    /// <summary>Counts the escape letter in front of a decoded number's digits; a malformed number stays 0.</summary>
    private static int CountLetter(int digitsUsed) => digitsUsed == 0 ? 0 : digitsUsed + 1;

    /// <summary>Gets a hexadecimal digit's value, or -1 for any other character.</summary>
    private static int DigitValue(char digit) =>
        char.IsAsciiHexDigit(digit) ? int.Parse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture) : -1;
}
