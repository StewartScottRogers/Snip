using System.Globalization;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The longest prefix of a text that reads as a number, after leading white space: an optional sign, digits, an
/// optional fraction and an exponent only when digits follow its <c>e</c>. CAST (<c>lang_expr.html</c> section 13) and
/// arithmetic read text through it: <c>'12abc'</c> is 12, <c>'1e'</c> is 1, <c>'0x10'</c> is 0 and <c>'abc'</c> has no
/// prefix at all.
/// </summary>
internal readonly record struct SqlNumericPrefix
{
    // A whole REAL read from text becomes an INTEGER under CAST AS NUMERIC when it fits a 51-bit signed integer,
    // [-2^51, 2^51) (lang_expr.html section 13; observed, sqlite3 3.50.4: -2^51 becomes an INTEGER, 2^51 stays REAL).
    private const double LosslessIntegerLimit = 2251799813685248.0;
    private const double TwoToThe63 = 9223372036854775808.0;
    private static readonly char[] WhiteSpace = [' ', '\t', '\n', '\v', '\f', '\r'];

    private SqlNumericPrefix(string number, string integer, bool looksReal)
    {
        Number = number;
        Integer = integer;
        LooksReal = looksReal;
    }

    /// <summary>The whole numeric prefix, or empty when there is none.</summary>
    private string Number { get; }

    /// <summary>The sign and digits before any point, or empty when no digit comes before it.</summary>
    private string Integer { get; }

    /// <summary>True when the prefix has a decimal point or an exponent.</summary>
    private bool LooksReal { get; }

    /// <summary>Reads the numeric prefix of <paramref name="text"/>.</summary>
    internal static SqlNumericPrefix Read(string text)
    {
        string trimmed = text.TrimStart(WhiteSpace);
        int digitsStart = IsSign(CharacterAt(trimmed, 0)) ? 1 : 0;
        int integerEnd = SkipDigits(trimmed, digitsStart);
        bool hasPoint = CharacterAt(trimmed, integerEnd) == '.';
        int end = hasPoint ? SkipDigits(trimmed, integerEnd + 1) : integerEnd;
        int digitCount = end - digitsStart - (hasPoint ? 1 : 0);
        if (digitCount == 0)
        {
            return new SqlNumericPrefix(string.Empty, string.Empty, false);
        }

        int exponentEnd = ExponentEnd(trimmed, end);
        string integer = integerEnd > digitsStart ? trimmed[..integerEnd] : string.Empty;
        return new SqlNumericPrefix(trimmed[..exponentEnd], integer, exponentEnd > integerEnd);
    }

    /// <summary>The prefix as arithmetic reads it: an INTEGER when it is a whole number that fits, otherwise a REAL; 0 when there is none.</summary>
    internal SqlValue ToNumber()
    {
        if (Number.Length == 0)
        {
            return SqlValue.FromInteger(0);
        }

        return !LooksReal && long.TryParse(Number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole)
            ? SqlValue.FromInteger(whole)
            : SqlValue.FromReal(ParseReal(Number));
    }

    /// <summary>The prefix as CAST AS NUMERIC reads it: as <see cref="ToNumber"/>, but a whole REAL in [-2^51, 2^51) becomes an INTEGER.</summary>
    internal SqlValue ToNumeric()
    {
        SqlValue number = ToNumber();
        if (number.StorageClass == SqlStorageClass.Real && number.Real >= -LosslessIntegerLimit && number.Real < LosslessIntegerLimit && number.Real == Math.Floor(number.Real))
        {
            return SqlValue.FromInteger((long)number.Real);
        }

        return number;
    }

    /// <summary>The integer prefix as CAST AS INTEGER reads it: 0 when there is none, clamped to 64 bits.</summary>
    internal long ToInteger()
    {
        if (Integer.Length == 0)
        {
            return 0;
        }

        return long.TryParse(Integer, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole)
            ? whole
            : Integer[0] == '-' ? long.MinValue : long.MaxValue;
    }

    /// <summary>The prefix as CAST AS REAL reads it: 0.0 when there is none.</summary>
    internal double ToReal() => Number.Length == 0 ? 0.0 : ParseReal(Number);

    /// <summary>A REAL truncated toward zero to an INTEGER, clamped to 64 bits (<c>lang_expr.html</c> section 13).</summary>
    internal static long TruncateToInteger(double real) => real switch
    {
        >= TwoToThe63 => long.MaxValue,
        <= -TwoToThe63 => long.MinValue,
        _ => (long)real,
    };

    private static double ParseReal(string number) => double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static char CharacterAt(string text, int index) => index < text.Length ? text[index] : '\0';

    private static bool IsSign(char character) => character is '+' or '-';

    private static int SkipDigits(string text, int start)
    {
        int index = start;
        while (char.IsAsciiDigit(CharacterAt(text, index)))
        {
            index++;
        }

        return index;
    }

    private static int ExponentEnd(string text, int start)
    {
        if (char.ToUpperInvariant(CharacterAt(text, start)) != 'E')
        {
            return start;
        }

        int digitsStart = IsSign(CharacterAt(text, start + 1)) ? start + 2 : start + 1;
        int digitsEnd = SkipDigits(text, digitsStart);
        return digitsEnd > digitsStart ? digitsEnd : start;
    }
}
