using System.Globalization;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads what names a group: backreferences and calls of a group's pattern.</summary>
/// <param name="cursor">Where the pattern is read.</param>
/// <param name="groups">The pattern's groups.</param>
/// <param name="checks">What is checked once all is read.</param>
internal sealed class Pcre2ReferenceReader(Pcre2Cursor cursor, Pcre2GroupTable groups, Pcre2Checks checks)
{
    private const string Recursion = "recursion or a call of a group";

    private const string AfterG = "\\g is not followed by a braced, angle-bracketed, or quoted name/number or by a plain number";

    /// <summary>Reads the digits of <c>\1</c> and the like.</summary>
    /// <param name="flags">The settings.</param>
    /// <returns>The backreference; null when the digits are a character's number, and then nothing is read.</returns>
    public Pcre2BackReference? ReadDigits(Pcre2Flags flags)
    {
        int start = cursor.Index;
        string digits = cursor.TakeWhile(char.IsAsciiDigit);
        int number = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) ? parsed : int.MaxValue;
        if (number < 10 || digits[0] >= '8' || number <= groups.Count)
        {
            cursor.Require(number <= Pcre2GroupTable.GreatestNumber, Pcre2Reasons.GroupNumberTooBig);
            return Refer(new Pcre2GroupReference(cursor.Index - 1, number, string.Empty), flags);
        }

        cursor.Index = start;
        return null;
    }

    /// <summary>Reads what follows <c>\g</c>.</summary>
    /// <param name="flags">The settings.</param>
    public Pcre2Node ReadG(Pcre2Flags flags)
    {
        int start = cursor.Index;
        char opening = cursor.Current;
        if (opening is '<' or '\'')
        {
            return ReadCallAfterG(opening == '<' ? '>' : opening, flags);
        }

        if (!cursor.Take("{"))
        {
            cursor.Require(groups.IsAtNumber(), AfterG);
            return ReferByNumber(ReadExisting(tooBigAt: null, start), flags);
        }

        return ReadBraced(start, flags);
    }

    private Pcre2BackReference ReadBraced(int start, Pcre2Flags flags)
    {
        cursor.SkipBlanks();
        if (!groups.IsAtNumber())
        {
            return ReferByName('}', flags);
        }

        int number = ReadExisting(tooBigAt: start, start);
        cursor.SkipBlanks();
        if (!cursor.Take("}"))
        {
            cursor.Refuse(start, AfterG);
        }

        return ReferByNumber(number, flags);
    }

    /// <summary>Reads what follows <c>\k</c>.</summary>
    /// <param name="flags">The settings.</param>
    public Pcre2BackReference ReadK(Pcre2Flags flags)
    {
        char opening = cursor.Current;
        cursor.Require(opening is '{' or '<' or '\'', "\\k is not followed by a braced, angle-bracketed, or quoted name");
        cursor.Index++;
        return ReferByName(opening switch { '{' => '}', '<' => '>', _ => opening }, flags);
    }

    /// <summary>Reads a backreference by name.</summary>
    /// <param name="end">What ends the name.</param>
    /// <param name="flags">The settings.</param>
    public Pcre2BackReference ReferByName(char end, Pcre2Flags flags)
    {
        (int index, string name) = groups.ReadName(end, flags.IsUnicode);
        return Refer(new Pcre2GroupReference(index, 0, name), flags);
    }

    /// <summary>Reads a call of a group by its name.</summary>
    /// <param name="end">What ends the name.</param>
    /// <param name="flags">The settings.</param>
    /// <returns>The call.</returns>
    public Pcre2Node CallByName(char end, Pcre2Flags flags)
    {
        (int index, string name) = groups.ReadName(end, flags.IsUnicode);
        return Call(new Pcre2GroupReference(index, 0, name));
    }

    /// <summary>Reads a call of a group by its number, or of the whole pattern as <c>(?R)</c>, up to the closing parenthesis.</summary>
    public Pcre2Node CallByNumber()
    {
        bool isWhole = cursor.Take("R");
        cursor.Require(isWhole || groups.IsAtNumber(), "digit expected after (?+ or (?-");
        int number = isWhole ? 0 : ReadExisting(tooBigAt: null, missingAt: null);
        Pcre2GroupReference called = new(cursor.Index, number, string.Empty);
        cursor.Require(cursor.Take(")"), isWhole ? "(?R (recursive pattern call) must be followed by a closing parenthesis" : Pcre2Reasons.MissingParenthesis);
        return Call(called);
    }

    private Pcre2Node ReadCallAfterG(char end, Pcre2Flags flags)
    {
        int start = cursor.Index++;
        if (!groups.IsAtNumber())
        {
            return CallByName(end, flags);
        }

        int number = ReadExisting(tooBigAt: start, missingAt: start);
        Pcre2GroupReference called = new(cursor.Index, number, string.Empty);
        if (cursor.Current != end)
        {
            cursor.Refuse(start, AfterG);
        }

        cursor.Index++;
        return Call(called);
    }

    /// <summary>Reads a number that must not count back past the first group.</summary>
    /// <param name="tooBigAt">Where the fault is when the number is too big; null for after it.</param>
    /// <param name="missingAt">Where the fault is when there is no such group; null for after the number.</param>
    private int ReadExisting(int? tooBigAt, int? missingAt)
    {
        int? number = groups.ReadNumber(tooBigAt);
        if (number is null)
        {
            cursor.Refuse(missingAt ?? cursor.Index, Pcre2Reasons.NoSuchGroup);
        }

        return number.Value;
    }

    private Pcre2BackReference ReferByNumber(int number, Pcre2Flags flags)
    {
        cursor.Require(number > 0, Pcre2Reasons.NoSuchGroup);
        return Refer(new Pcre2GroupReference(cursor.Index - 1, number, string.Empty), flags);
    }

    private Pcre2BackReference Refer(Pcre2GroupReference group, Pcre2Flags flags)
    {
        checks.AddReference(group);
        if (flags is { IgnoresCase: true, IsCaselessRestricted: true })
        {
            // Neither .NET's backreference nor the text made ready for it can keep ASCII apart.
            checks.AddBacktracking();
        }

        return new Pcre2BackReference(group, flags.IgnoresCase) { IsCaselessRestricted = flags.IsCaselessRestricted };
    }

    private Pcre2Call Call(Pcre2GroupReference called)
    {
        checks.AddReference(called);
        checks.AddBacktracking();
        return new Pcre2Call(called);
    }
}
