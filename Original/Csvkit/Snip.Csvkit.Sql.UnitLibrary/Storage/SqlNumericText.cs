using System.Globalization;

namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// Reads text as a number when it is a well-formed integer or real literal (<c>datatype3.html</c> section 3): an
/// optional sign, digits with an optional fraction (or a fraction alone), and an optional exponent, with white space
/// (space, tab, line feed, vertical tab, form feed, carriage return) allowed around it. Hexadecimal literals and
/// <c>_</c> separators are not well-formed here. These details are observed from the sqlite3 3.50.4 shell.
/// </summary>
internal static class SqlNumericText
{
    private static readonly char[] WhiteSpace = [' ', '\t', '\n', '\v', '\f', '\r'];

    /// <summary>
    /// Reads <paramref name="text"/> as an INTEGER when it is an integer literal that fits 64 bits, or as a REAL when it
    /// is a real literal or a larger integer literal. An overflowing exponent reads as infinity, an underflowing one as 0.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="number">The number read, or <see langword="null"/>.</param>
    /// <returns>True when the text is a well-formed numeric literal.</returns>
    internal static bool TryRead(string text, out SqlValue? number)
    {
        string literal = text.Trim(WhiteSpace);
        number = null;
        if (!IsWellFormed(literal, out bool isInteger))
        {
            return false;
        }

        number = isInteger && long.TryParse(literal, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long integer)
            ? SqlValue.FromInteger(integer)
            : SqlValue.FromReal(double.Parse(literal, NumberStyles.Float, CultureInfo.InvariantCulture));
        return true;
    }

    private static bool IsWellFormed(string literal, out bool isInteger)
    {
        int index = SkipSign(literal, 0);
        int integerDigits = CountDigits(literal, index);
        index += integerDigits;
        bool hasPoint = CharacterAt(literal, index) == '.';
        int fractionDigits = hasPoint ? CountDigits(literal, index + 1) : 0;
        index += hasPoint ? 1 + fractionDigits : 0;
        int exponentLength = ExponentLength(literal, index);
        isInteger = !hasPoint && exponentLength == 0;
        return integerDigits + fractionDigits > 0 && index + exponentLength == literal.Length;
    }

    /// <summary>The length of a well-formed exponent at <paramref name="index"/> (<c>e</c>, a sign, digits), or 0.</summary>
    private static int ExponentLength(string literal, int index)
    {
        if (CharacterAt(literal, index) is not ('e' or 'E'))
        {
            return 0;
        }

        int digitsStart = SkipSign(literal, index + 1);
        int digits = CountDigits(literal, digitsStart);
        return digits > 0 ? digitsStart + digits - index : 0;
    }

    private static int SkipSign(string literal, int index) => CharacterAt(literal, index) is '+' or '-' ? index + 1 : index;

    private static int CountDigits(string literal, int start)
    {
        int index = start;
        while (char.IsAsciiDigit(CharacterAt(literal, index)))
        {
            index++;
        }

        return index - start;
    }

    /// <summary>The character at <paramref name="index"/>, or U+0000 past the end.</summary>
    private static char CharacterAt(string literal, int index) => index < literal.Length ? literal[index] : '\0';
}
