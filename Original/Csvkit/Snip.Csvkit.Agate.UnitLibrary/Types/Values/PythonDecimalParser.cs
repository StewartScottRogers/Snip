using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// CPython 3.14's <c>_pydecimal._parser</c> regular expression and the string branch of
/// <c>Decimal.__new__</c>, read by hand over code points so that every Unicode decimal digit
/// (<c>\d</c>) counts and letters match as <c>re.IGNORECASE</c> matches them.
/// </summary>
internal static class PythonDecimalParser
{
    /// <summary>Reads <paramref name="value"/> as <c>Decimal(value)</c> does.</summary>
    /// <param name="value">The text to read.</param>
    /// <returns>The decimal, or <see langword="null"/> where <c>_parser</c> finds no match.</returns>
    public static PythonDecimal? Parse(string value)
    {
        string text = PythonStrings.Strip(value).Replace("_", string.Empty, StringComparison.Ordinal);
        Rune[] runes = [.. text.EnumerateRunes()];
        int position = 0;
        bool negative = false;
        if (runes.Length > 0 && (runes[0].Value == '+' || runes[0].Value == '-'))
        {
            negative = runes[0].Value == '-';
            position = 1;
        }

        return StartsNumber(runes, position)
            ? ParseFinite(runes, position, negative)
            : ParseSpecial(runes, position, negative);
    }

    /// <summary>The look-ahead <c>(?=\d|\.\d)</c>.</summary>
    private static bool StartsNumber(Rune[] runes, int position) =>
        IsDigitAt(runes, position) || (IsAt(runes, position, '.') && IsDigitAt(runes, position + 1));

    /// <summary>The branch <c>(?P&lt;int&gt;\d*)(\.(?P&lt;frac&gt;\d*))?(E(?P&lt;exp&gt;[-+]?\d+))?\z</c>.</summary>
    private static PythonDecimal? ParseFinite(Rune[] runes, int position, bool negative)
    {
        string integerPart = ReadDigits(runes, ref position);
        string fractionPart = ReadFraction(runes, ref position);
        BigInteger? exponent = ReadExponentPart(runes, ref position);
        if (exponent is null || position != runes.Length)
        {
            return null;
        }

        string coefficient = (integerPart + fractionPart).TrimStart('0');
        return new PythonDecimal(negative, coefficient.Length == 0 ? "0" : coefficient, exponent.Value - fractionPart.Length, PythonDecimalKind.Finite);
    }

    /// <summary>The group <c>(\.(?P&lt;frac&gt;\d*))?</c>.</summary>
    private static string ReadFraction(Rune[] runes, ref int position)
    {
        if (!IsAt(runes, position, '.'))
        {
            return string.Empty;
        }

        position++;
        return ReadDigits(runes, ref position);
    }

    /// <summary>The group <c>(E(?P&lt;exp&gt;[-+]?\d+))?</c>: zero when absent, <see langword="null"/> when it has no digit.</summary>
    private static BigInteger? ReadExponentPart(Rune[] runes, ref int position)
    {
        if (position >= runes.Length || !MatchesIgnoringCase(runes[position], 'e'))
        {
            return BigInteger.Zero;
        }

        position++;
        return ReadExponent(runes, ref position);
    }

    /// <summary>The branches <c>Inf(inity)?</c> and <c>(?P&lt;signal&gt;s)?NaN(?P&lt;diag&gt;\d*)</c>.</summary>
    private static PythonDecimal? ParseSpecial(Rune[] runes, int position, bool negative) =>
        MatchesWord(runes, position, "inf") ? ParseInfinity(runes, position + 3, negative) : ParseNaN(runes, position, negative);

    /// <summary>The rest of <c>Inf(inity)?</c> after <c>Inf</c>.</summary>
    private static PythonDecimal? ParseInfinity(Rune[] runes, int position, bool negative)
    {
        int end = MatchesWord(runes, position, "inity") ? position + 5 : position;
        return end == runes.Length ? new PythonDecimal(negative, "0", BigInteger.Zero, PythonDecimalKind.Infinity) : null;
    }

    /// <summary>The branch <c>(?P&lt;signal&gt;s)?NaN(?P&lt;diag&gt;\d*)</c>.</summary>
    private static PythonDecimal? ParseNaN(Rune[] runes, int position, bool negative)
    {
        bool signaling = position < runes.Length && MatchesIgnoringCase(runes[position], 's');
        position += signaling ? 1 : 0;
        if (!MatchesWord(runes, position, "nan"))
        {
            return null;
        }

        position += 3;
        string payload = ReadDigits(runes, ref position).TrimStart('0');
        PythonDecimalKind kind = signaling ? PythonDecimalKind.SignalingNaN : PythonDecimalKind.QuietNaN;
        return position == runes.Length ? new PythonDecimal(negative, payload, BigInteger.Zero, kind) : null;
    }

    /// <summary>The group <c>[-+]?\d+</c>, or <see langword="null"/> when it has no digit.</summary>
    private static BigInteger? ReadExponent(Rune[] runes, ref int position)
    {
        bool negative = IsAt(runes, position, '-');
        position += negative || IsAt(runes, position, '+') ? 1 : 0;
        string digits = ReadDigits(runes, ref position);
        if (digits.Length == 0)
        {
            return null;
        }

        BigInteger magnitude = BigInteger.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
        return negative ? -magnitude : magnitude;
    }

    /// <summary>Reads <c>\d*</c>, giving each digit's value as an ASCII digit, as <c>int()</c> reads it.</summary>
    private static string ReadDigits(Rune[] runes, ref int position)
    {
        StringBuilder digits = new();
        while (IsDigitAt(runes, position))
        {
            digits.Append((char)('0' + (int)Rune.GetNumericValue(runes[position])));
            position++;
        }

        return digits.ToString();
    }

    private static bool IsDigitAt(Rune[] runes, int position) =>
        position < runes.Length && Rune.GetUnicodeCategory(runes[position]) == UnicodeCategory.DecimalDigitNumber;

    private static bool IsAt(Rune[] runes, int position, char character) =>
        position < runes.Length && runes[position].Value == character;

    private static bool MatchesWord(Rune[] runes, int position, string word)
    {
        if (position + word.Length > runes.Length)
        {
            return false;
        }

        for (int index = 0; index < word.Length; index++)
        {
            if (!MatchesIgnoringCase(runes[position + index], word[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Matches one code point against a lower-case ASCII letter as <c>re.IGNORECASE</c> does: by its
    /// lower case, or by <c>sre</c>'s extra equivalences U+0131 for <c>i</c> and U+017F for <c>s</c>.
    /// </summary>
    private static bool MatchesIgnoringCase(Rune rune, char letter) =>
        Rune.ToLowerInvariant(rune).Value == letter
        || (letter == 'i' && rune.Value == 0x131)
        || (letter == 's' && rune.Value == 0x17F);
}
