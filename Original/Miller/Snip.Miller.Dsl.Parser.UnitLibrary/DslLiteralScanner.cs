namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Measures the longest number, string literal or braced name at a position, as Miller's lexer
/// does. Each method returns the length matched, or 0 when nothing of its kind matches there.
/// </summary>
internal static class DslLiteralScanner
{
    private const string SingleCharacterEscapes = "\"\\/bfnrt89dswDSW.*%^$+()&[]";

    // Delegates held in fields, so that no call site converts a method group (and caches it) itself.
    private static readonly Func<char, bool> IsDecimalDigit = char.IsAsciiDigit;
    private static readonly Func<char, bool> IsHexDigit = char.IsAsciiHexDigit;
    private static readonly Func<char, bool> IsOctalDigit = character => character is >= '0' and <= '7';

    /// <summary>Measures a decimal, hexadecimal (<c>0x</c>) or octal (<c>0o</c>) integer or a float.</summary>
    /// <param name="text">The program.</param>
    /// <param name="start">Where the number would start.</param>
    /// <param name="isFloat">Whether the longest match is a float.</param>
    /// <returns>The length of the longest number at <paramref name="start"/>, or 0.</returns>
    public static int MeasureNumber(string text, int start, out bool isFloat)
    {
        int prefixed = MeasurePrefixedInteger(text, start);
        int decimalLength = MeasureDecimal(text, start, out isFloat);
        if (prefixed > decimalLength)
        {
            isFloat = false;
            return prefixed;
        }

        return decimalLength;
    }

    /// <summary>Measures a string literal starting at the double quote at <paramref name="start"/>.</summary>
    /// <param name="text">The program.</param>
    /// <param name="start">The position of the opening double quote.</param>
    /// <returns>The length including both quotes, or 0 when the string is unterminated or holds a bad escape or a control character.</returns>
    public static int MeasureString(string text, int start)
    {
        int position = start + 1;
        while (position < text.Length)
        {
            char character = text[position];
            if (character == '"')
            {
                return position + 1 - start;
            }

            int step = character == '\\' ? MeasureEscape(text, position) : (DslCharacterClasses.IsStringCharacter(character) ? 1 : 0);
            if (step == 0)
            {
                return 0;
            }

            position += step;
        }

        return 0;
    }

    /// <summary>Measures <c>${...}</c> or <c>@{...}</c> starting at the sigil at <paramref name="start"/>.</summary>
    /// <param name="text">The program.</param>
    /// <param name="start">The position of the sigil, which is followed by <c>{</c>.</param>
    /// <returns>The length of the longest braced name, or 0.</returns>
    public static int MeasureBracedName(string text, int start)
    {
        int position = start + 2;
        int longest = 0;
        while (position < text.Length)
        {
            if (text[position] == '}')
            {
                return position > start + 2 ? position + 1 - start : 0;
            }

            int step = MeasureBracedCharacter(text, position);
            if (step == 0)
            {
                return longest;
            }

            longest = LongestAfterBracedStep(text, position, step, start, longest);
            position += step;
        }

        return longest;
    }

    /// <summary>A backslash before } may also be a name character, with the } closing the name there.</summary>
    private static int LongestAfterBracedStep(string text, int position, int step, int start, int longest)
    {
        return step == 2 && text[position + 1] == '}' ? position + 2 - start : longest;
    }

    private static int MeasureBracedCharacter(string text, int position)
    {
        char character = text[position];
        if (character == '\\' && "{}".Contains(CharacterAt(text, position + 1)))
        {
            return 2;
        }

        return DslCharacterClasses.IsBracedNameCharacter(character) ? 1 : 0;
    }

    private static int MeasureEscape(string text, int backslash)
    {
        char escaped = CharacterAt(text, backslash + 1);
        if (SingleCharacterEscapes.Contains(escaped))
        {
            return 2;
        }

        return IsOctalDigit(escaped) ? 1 + CountWhile(text, backslash + 1, 3, IsOctalDigit) : MeasureHexEscape(text, backslash, escaped);
    }

    private static int MeasureHexEscape(string text, int backslash, char escaped)
    {
        int hexDigits = escaped == 'u' ? 4 : ("xX".Contains(escaped) ? 2 : 0);
        return hexDigits > 0 && CountWhile(text, backslash + 2, hexDigits, IsHexDigit) == hexDigits ? hexDigits + 2 : 0;
    }

    private static int MeasurePrefixedInteger(string text, int start)
    {
        char marker = CharacterAt(text, start + 1);
        if (CharacterAt(text, start) != '0' || !"xo".Contains(marker))
        {
            return 0;
        }

        Func<char, bool> isDigit = marker == 'x' ? IsHexDigit : IsOctalDigit;
        int digits = CountWhile(text, start + 2, int.MaxValue, isDigit);
        return digits > 0 ? digits + 2 : 0;
    }

    private static int MeasureDecimal(string text, int start, out bool isFloat)
    {
        int integerDigits = CountWhile(text, start, int.MaxValue, IsDecimalDigit);
        int fraction = CharacterAt(text, start + integerDigits) == '.'
            ? 1 + CountWhile(text, start + integerDigits + 1, int.MaxValue, IsDecimalDigit)
            : 0;
        if (integerDigits == 0 && fraction < 2)
        {
            isFloat = false;
            return 0;
        }

        int mantissa = integerDigits + fraction;
        int exponent = MeasureExponent(text, start + mantissa);
        isFloat = fraction > 0 || exponent > 0;
        return mantissa + exponent;
    }

    private static int MeasureExponent(string text, int start)
    {
        if (!"eE".Contains(CharacterAt(text, start)))
        {
            return 0;
        }

        int signLength = "+-".Contains(CharacterAt(text, start + 1)) ? 1 : 0;
        int digits = CountWhile(text, start + 1 + signLength, int.MaxValue, IsDecimalDigit);
        return digits > 0 ? 1 + signLength + digits : 0;
    }

    private static char CharacterAt(string text, int position)
    {
        return position < text.Length ? text[position] : '\0';
    }

    private static int CountWhile(string text, int start, int limit, Func<char, bool> predicate)
    {
        int count = 0;
        while (count < limit && start + count < text.Length && predicate(text[start + count]))
        {
            count++;
        }

        return count;
    }
}
