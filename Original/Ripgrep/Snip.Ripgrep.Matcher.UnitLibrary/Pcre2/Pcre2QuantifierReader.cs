using System.Globalization;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads how often a part is repeated.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2QuantifierReader(Pcre2Cursor cursor)
{
    private const int MostRepetitions = 65535;

    /// <summary>Reads a quantifier, without the <c>?</c> or <c>+</c> that may follow it.</summary>
    /// <returns>The least and the greatest number of times; null when no quantifier is next, and then nothing is read.</returns>
    public (int Least, int? Most)? Read()
    {
        switch (cursor.Current)
        {
            case '*':
                cursor.Index++;
                return (0, null);
            case '+':
                cursor.Index++;
                return (1, null);
            case '?':
                cursor.Index++;
                return (0, 1);
            case '{':
                return ReadCounted();
            default:
                return null;
        }
    }

    private (int Least, int? Most)? ReadCounted()
    {
        int start = cursor.Index++;
        (int Index, string Digits) least = ReadDigits();
        (int Index, string Digits) most = least;
        if (cursor.Take(","))
        {
            most = ReadDigits();
        }

        if (!cursor.Take("}") || (least.Digits + most.Digits).Length == 0)
        {
            cursor.Index = start;
            return null;
        }

        int from = ToCount(least) ?? 0;
        int? to = ToCount(most);
        if (to < from)
        {
            cursor.Refuse(cursor.Index - 1, "numbers out of order in {} quantifier");
        }

        return (from, to);
    }

    /// <summary>Reads digits with blanks around them, and gives the index after the digits.</summary>
    private (int Index, string Digits) ReadDigits()
    {
        cursor.SkipBlanks();
        string digits = cursor.TakeWhile(char.IsAsciiDigit);
        int end = cursor.Index;
        cursor.SkipBlanks();
        return (end, digits);
    }

    private int? ToCount((int Index, string Digits) number)
    {
        if (number.Digits.Length == 0)
        {
            return null;
        }

        if (!int.TryParse(number.Digits, NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count > MostRepetitions)
        {
            cursor.Refuse(number.Index, "number too big in {} quantifier");
        }

        return count;
    }
}
