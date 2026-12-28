using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The groups of a pattern: their numbers and names, and what names them.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2GroupTable(Pcre2Cursor cursor)
{
    /// <summary>The greatest number of a group.</summary>
    public const int GreatestNumber = 65535;

    private const int LongestName = 128;

    private readonly Dictionary<string, int> names = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SortedSet<int>> numbersByName = new(StringComparer.Ordinal);
    private readonly Dictionary<int, string> namesByNumber = [];

    /// <summary>The number of the last group opened.</summary>
    public int Count { get; set; }

    /// <summary>For each name, the number a replacement that names it gets: the greatest of the groups with the name, as in rg.</summary>
    public IReadOnlyDictionary<string, int> Names => names;

    /// <summary>The numbers of the groups with a name, the least first; empty when there is none.</summary>
    /// <param name="name">The name.</param>
    public IReadOnlyList<int> NumbersOf(string name) => numbersByName.TryGetValue(name, out SortedSet<int>? numbers) ? [.. numbers] : [];

    /// <summary>Opens a group that captures.</summary>
    /// <returns>Its number.</returns>
    public int Open() => ++Count;

    /// <summary>Opens a group with a name, which is next with what ends it.</summary>
    /// <param name="end">What ends the name.</param>
    /// <param name="isUnicode">Whether a name can hold letters outside ASCII.</param>
    /// <param name="allowsDuplicates">Whether another group can have the name, as after <c>(?J)</c>.</param>
    /// <returns>Its number.</returns>
    public int OpenNamed(char end, bool isUnicode, bool allowsDuplicates)
    {
        string name = ReadName(end, isUnicode).Name;
        int number = Open();

        // In (?|...) groups can share a number, and then a name.
        numbersByName.TryAdd(name, []);
        SortedSet<int> numbers = numbersByName[name];
        cursor.Require(allowsDuplicates || numbers.All(same => same == number), "two named subpatterns have the same name (PCRE2_DUPNAMES not set)");
        cursor.Require(
            namesByNumber.GetValueOrDefault(number, name) == name, "different names for subpatterns of the same number are not allowed");
        numbers.Add(number);
        names[name] = numbers.Max;
        namesByNumber[number] = name;
        return number;
    }

    /// <summary>Reads the name of a group and what ends it.</summary>
    /// <param name="end">What ends it. Before a brace there can be blanks.</param>
    /// <param name="isUnicode">Whether it can hold letters outside ASCII.</param>
    /// <returns>Where the name starts, and the name.</returns>
    public (int Index, string Name) ReadName(char end, bool isUnicode)
    {
        if (end == '}')
        {
            cursor.SkipBlanks();
        }

        int start = cursor.Index;
        cursor.Require(!IsDigit(cursor.CurrentRune, isUnicode), "subpattern name must start with a non-digit");
        while (IsNameCharacter(cursor.CurrentRune, isUnicode))
        {
            cursor.TakeCodePoint();
        }

        string name = cursor.Pattern[start..cursor.Index];
        cursor.Require(name.Length > 0, Pcre2Reasons.NameExpected);
        cursor.Require(Encoding.UTF8.GetByteCount(name) <= LongestName, $"subpattern name is too long (maximum {LongestName} code units)");
        if (end == '}')
        {
            cursor.SkipBlanks();
        }

        cursor.Require(cursor.Current == end, "syntax error in subpattern name (missing terminator?)");
        cursor.Index++;
        return (start, name);
    }

    /// <summary>Reads digits, with a sign before them when the number is counted from here.</summary>
    /// <param name="tooBigAt">Where the fault is when the number is too big; null for after the digits.</param>
    /// <returns>The group's number, or null when there is none so far back. The number is past the last group when there is no such group.</returns>
    /// <exception cref="RipgrepPatternException">The number is too big, or counts zero groups from here.</exception>
    public int? ReadNumber(int? tooBigAt = null)
    {
        char sign = cursor.Current;
        bool isRelative = !char.IsAsciiDigit(sign);
        cursor.Index += isRelative ? 1 : 0;
        int number = ReadDigits(tooBigAt);
        return isRelative ? CountFromHere(sign, number, tooBigAt) : number;
    }

    private int ReadDigits(int? tooBigAt)
    {
        string digits = cursor.TakeWhile(char.IsAsciiDigit);
        if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number > GreatestNumber)
        {
            cursor.Refuse(tooBigAt ?? cursor.Index, Pcre2Reasons.GroupNumberTooBig);
        }

        return number;
    }

    private int? CountFromHere(char sign, int number, int? zeroAt)
    {
        if (number == 0)
        {
            cursor.Refuse(zeroAt ?? cursor.Index, Pcre2Reasons.RelativeZero);
        }

        if (sign == '+')
        {
            return Count + number;
        }

        return number <= Count ? Count + 1 - number : null;
    }

    /// <summary>Whether a number is next, with or without a sign.</summary>
    public bool IsAtNumber() => char.IsAsciiDigit(cursor.Current) || (cursor.Current is '+' or '-' && char.IsAsciiDigit(cursor.Peek(1)));

    private static bool IsDigit(Rune character, bool isUnicode) => (isUnicode || character.IsAscii) && Rune.IsDigit(character);

    private static bool IsNameCharacter(Rune character, bool isUnicode) =>
        character.Value == '_' || ((isUnicode || character.IsAscii) && (Rune.IsLetter(character) || Rune.IsDigit(character)));
}
