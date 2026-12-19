using System.Globalization;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// Reads the longest numeric prefix of a text, as SQLite does when a function such as <c>abs()</c>, <c>round()</c> or
/// <c>sum()</c> takes a TEXT or BLOB argument that is not a well-formed number: <c>abs('12abc')</c> is <c>12.0</c> and
/// <c>abs('abc')</c> is <c>0.0</c> (<c>lang_corefunc.html</c>, "abs(X)"). The details are observed from the sqlite3
/// 3.50.4 shell: leading white space (space, tab, line feed, vertical tab, form feed, carriage return) is skipped, then
/// an optional sign, digits with an optional fraction, and an exponent only when digits follow its <c>e</c>
/// (<c>'1e'</c> is <c>1.0</c>); hexadecimal and <c>_</c> separators are not read (<c>'0x10'</c> is <c>0.0</c>).
/// </summary>
internal static class SqlNumericPrefix
{
    /// <summary>The number the longest numeric prefix of <paramref name="text"/> spells, or 0 when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number; an overflowing exponent reads as infinity.</returns>
    internal static double ReadReal(string text)
    {
        int signStart = SkipWhiteSpace(text);
        int wholeStart = SkipSign(text, signStart);
        int wholeEnd = SkipDigits(text, wholeStart);
        bool hasPoint = CharacterAt(text, wholeEnd) == '.';
        int fractionEnd = hasPoint ? SkipDigits(text, wholeEnd + 1) : wholeEnd;
        string fraction = hasPoint ? text[(wholeEnd + 1)..fractionEnd] : string.Empty;
        if (wholeEnd == wholeStart && fraction.Length == 0)
        {
            return 0.0;
        }

        string literal = text[signStart..wholeEnd] + "." + fraction + "0" + ReadExponent(text, fractionEnd);
        return double.Parse(literal, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The integer the longest integer prefix of <paramref name="text"/> spells (white space, a sign, digits), or 0
    /// when there is none; <c>'1e1'</c> is 1 and <c>'3x'</c> is 3 (observed, <c>round(X, Y)</c>'s Y). A value beyond
    /// 64 bits is held at <see cref="long.MinValue"/> or <see cref="long.MaxValue"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The integer.</returns>
    internal static long ReadInteger(string text)
    {
        int signStart = SkipWhiteSpace(text);
        int digitsStart = SkipSign(text, signStart);
        int digitsEnd = SkipDigits(text, digitsStart);
        if (digitsEnd == digitsStart)
        {
            return 0;
        }

        bool negative = CharacterAt(text, signStart) == '-';
        string integer = text[signStart..digitsEnd];
        return long.TryParse(integer, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
            ? value
            : (negative ? long.MinValue : long.MaxValue);
    }

    /// <summary>An exponent at <paramref name="index"/> as <c>e</c>, a sign and digits, or empty when none is well-formed.</summary>
    private static string ReadExponent(string text, int index)
    {
        if (CharacterAt(text, index) is not ('e' or 'E'))
        {
            return string.Empty;
        }

        int digitsStart = SkipSign(text, index + 1);
        int digitsEnd = SkipDigits(text, digitsStart);
        return digitsEnd > digitsStart ? "e" + text[(index + 1)..digitsEnd] : string.Empty;
    }

    private static int SkipWhiteSpace(string text)
    {
        int index = 0;
        while (CharacterAt(text, index) is ' ' or '\t' or '\n' or '\v' or '\f' or '\r')
        {
            index++;
        }

        return index;
    }

    private static int SkipSign(string text, int index) => CharacterAt(text, index) is '+' or '-' ? index + 1 : index;

    private static int SkipDigits(string text, int index)
    {
        while (char.IsAsciiDigit(CharacterAt(text, index)))
        {
            index++;
        }

        return index;
    }

    /// <summary>The character at <paramref name="index"/>, or U+0000 past the end.</summary>
    private static char CharacterAt(string text, int index) => index < text.Length ? text[index] : '\0';
}
