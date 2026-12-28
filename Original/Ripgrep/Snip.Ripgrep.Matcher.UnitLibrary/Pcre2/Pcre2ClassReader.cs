using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads a character class in brackets.</summary>
/// <param name="cursor">Where the pattern is read.</param>
/// <param name="escapes">Reads the escapes in it.</param>
internal sealed class Pcre2ClassReader(Pcre2Cursor cursor, Pcre2EscapeReader escapes)
{
    private const string InvalidRange = "invalid range in character class";
    private const string NoCollatingElements = "POSIX collating elements are not supported";
    private const string PosixMarks = ":.=";

    private static readonly string[] Escaped = ["\\]", "\\\\"];
    private static readonly string[] Cased = ["upper", "lower"];

    /// <summary>Refuses <c>[:name:]</c>, <c>[.name.]</c> and <c>[=name=]</c> outside a class.</summary>
    /// <exception cref="RipgrepPatternException">One of them is next.</exception>
    public void RefusePosixOutsideClass()
    {
        if (IsAtPosix())
        {
            cursor.Refuse(cursor.Index, cursor.Peek(1) == ':' ? "POSIX named classes are supported only within a class" : NoCollatingElements);
        }
    }

    /// <summary>Reads the class whose opening bracket is next.</summary>
    /// <param name="flags">The settings.</param>
    public CharacterClass Read(Pcre2Flags flags)
    {
        cursor.Index++;
        SkipNothing(flags);
        bool isNegated = cursor.Take("^");
        SkipNothing(flags);
        Members members = new(flags);
        if (cursor.Take("]"))
        {
            members.AddCharacter(']');
        }

        while (!cursor.Take("]"))
        {
            cursor.Require(!cursor.IsAtEnd, Pcre2Reasons.MissingBracket);
            ReadMember(members, flags);
        }

        CharacterClass read = members.ToClass();
        return isNegated ? read.Negate() : read;
    }

    /// <summary>Reads an escape that is a whole class by itself, as in <c>(?[...])</c>, where no hyphen after it makes a range.</summary>
    /// <param name="flags">The settings.</param>
    public CharacterClass ReadEscapeAlone(Pcre2Flags flags)
    {
        Pcre2Escape escape = escapes.ReadInClass(flags);
        if (escape.Characters is CharacterClass characters)
        {
            return characters;
        }

        Members members = new(flags);
        AddCharacter(members, escape.CodePoint!.Value, flags);
        return members.ToClass();
    }

    private void ReadMember(Members members, Pcre2Flags flags)
    {
        if (cursor.Take("\\Q"))
        {
            ReadQuoted(members, flags);
        }
        else if (cursor.IsAt("\\E") || (flags.IsExtendedInClass && Pcre2Cursor.IsBlank(cursor.Current)))
        {
            SkipNothing(flags);
        }
        else
        {
            ReadCharacters(members, flags);
        }
    }

    private void ReadCharacters(Members members, Pcre2Flags flags)
    {
        if (cursor.Current == '[' && IsAtPosix())
        {
            AddClass(members, ReadPosix(flags), flags);
        }
        else if (cursor.Current == '\\')
        {
            ReadEscape(members, flags);
        }
        else if (cursor.Current != '-' || !TakeRangeHyphen(members, flags))
        {
            AddCharacter(members, cursor.TakeCodePoint(), flags);
        }
    }

    /// <summary>Skips what means nothing: <c>\E</c>, an empty <c>\Q\E</c> and, with <c>(?xx)</c>, spaces and tabs.</summary>
    private void SkipNothing(Pcre2Flags flags)
    {
        while (cursor.Take("\\E") || cursor.Take("\\Q\\E") || (flags.IsExtendedInClass && (cursor.Take(" ") || cursor.Take("\t"))))
        {
        }
    }

    private void ReadQuoted(Members members, Pcre2Flags flags)
    {
        while (!cursor.Take("\\E"))
        {
            cursor.Require(!cursor.IsAtEnd, Pcre2Reasons.MissingBracket);
            AddCharacter(members, cursor.TakeCodePoint(), flags);
        }
    }

    private void ReadEscape(Members members, Pcre2Flags flags)
    {
        Pcre2Escape escape = escapes.ReadInClass(flags);
        if (escape.Characters is CharacterClass characters)
        {
            AddClass(members, characters, flags);
        }
        else
        {
            AddCharacter(members, escape.CodePoint!.Value, flags);
        }
    }

    private void AddCharacter(Members members, int codePoint, Pcre2Flags flags)
    {
        if (!flags.IsUnicode && codePoint >= 0x80)
        {
            // PCRE2 then reads each byte of it as a character.
            cursor.RefuseUnsupported(cursor.Index, "a character past 7F in a class with --no-unicode");
        }

        if (!members.AddCharacter(codePoint))
        {
            throw new Pcre2Fault(cursor.Pattern, cursor.Index, "range out of order in character class", BytesPast: -1).ToException();
        }
    }

    /// <summary>Adds a whole class, which can be neither end of a range.</summary>
    private void AddClass(Members members, CharacterClass characters, Pcre2Flags flags)
    {
        cursor.Require(members.AddClass(characters), InvalidRange);
        int end = cursor.Index;
        SkipNothing(flags);
        if (cursor.Take("-"))
        {
            int afterHyphen = cursor.Index;
            SkipNothing(flags);
            RefuseRangeEnd(afterHyphen, flags);
        }

        cursor.Index = end;
    }

    /// <summary>Refuses what comes after a class and a hyphen, unless the hyphen is the last character. A faulty escape is refused as such.</summary>
    private void RefuseRangeEnd(int afterHyphen, Pcre2Flags flags)
    {
        bool isEscape = cursor.Current == '\\' && !cursor.IsAt("\\Q");
        if (isEscape)
        {
            escapes.ReadInClass(flags);
        }

        if (isEscape || cursor.Current != ']')
        {
            cursor.Refuse(afterHyphen, InvalidRange);
        }
    }

    /// <summary>Reads a hyphen that makes a range with what is before and after it.</summary>
    /// <returns>Whether the hyphen did; else it is not read, and is a character like others.</returns>
    private bool TakeRangeHyphen(Members members, Pcre2Flags flags)
    {
        if (!members.CanStartRange)
        {
            return false;
        }

        int hyphen = cursor.Index++;
        SkipNothing(flags);
        if (cursor.Current == ']')
        {
            cursor.Index = hyphen;
            return false;
        }

        members.StartRange();
        return true;
    }

    /// <summary>Whether <c>[:</c>, <c>[.</c> or <c>[=</c> is next with its end in sight.</summary>
    public bool IsAtPosix()
    {
        char mark = cursor.Peek(1);
        return PosixMarks.Contains(mark) && HasPosixEnd(mark);
    }

    private bool HasPosixEnd(char mark)
    {
        string pattern = cursor.Pattern;
        for (int index = cursor.Index + 2; index + 1 < pattern.Length && pattern[index] != ']'; index++)
        {
            string next = pattern.Substring(index, 2);
            if (next == $"{mark}]")
            {
                return true;
            }

            if (next == $"[{mark}")
            {
                return false;
            }

            index += Escaped.Contains(next) ? 1 : 0;
        }

        return false;
    }

    /// <summary>Passes over the POSIX class that is next, whatever its name.</summary>
    public void SkipPosix()
    {
        string mark = cursor.Peek(1) + "]";
        cursor.Index = cursor.Pattern.IndexOf(mark, cursor.Index + 2, StringComparison.Ordinal) + mark.Length;
    }

    /// <summary>Reads the POSIX class that is next, as <see cref="IsAtPosix"/> says it is.</summary>
    /// <param name="flags">The settings.</param>
    public CharacterClass ReadPosix(Pcre2Flags flags)
    {
        string mark = cursor.Peek(1) + "]";
        int start = cursor.Index + 2;
        int end = cursor.Pattern.IndexOf(mark, start, StringComparison.Ordinal);
        cursor.Index = end + mark.Length;
        cursor.Require(mark == ":]", NoCollatingElements);
        bool isNegated = cursor.Pattern[start] == '^';
        string name = cursor.Pattern[(isNegated ? start + 1 : start)..end];
        CharacterClass? named = FindPosix(name, flags);
        cursor.Require(named is not null, "unknown POSIX class name");
        return isNegated ? named.Negate() : named;
    }

    private static CharacterClass? FindPosix(string name, Pcre2Flags flags)
    {
        if (name == "vertical")
        {
            return null;
        }

        bool isUnicode = flags.IsUnicodeClass(HeldBy(name));

        // With --no-unicode, or held to ASCII, PCRE2 lets upper and lower match either case; in Unicode text it does not.
        bool isEitherCase = flags.IgnoresCase && !isUnicode && Cased.Contains(name);
        return Pcre2Characters.Named(isEitherCase ? "alpha" : name, isUnicode);
    }

    /// <summary>Which of the settings of <c>(?a)</c> hold a POSIX class to ASCII.</summary>
    private static Pcre2AsciiClasses HeldBy(string name) =>
        name is "digit" or "xdigit" ? Pcre2AsciiClasses.Posix | Pcre2AsciiClasses.PosixDigits : Pcre2AsciiClasses.Posix;

    /// <summary>What has been read of a class.</summary>
    /// <param name="flags">The settings.</param>
    private sealed class Members(Pcre2Flags flags)
    {
        private readonly List<CharacterClass> classes = [];
        private readonly List<(int First, int Last)> ranges = [];
        private bool isInRange;

        /// <summary>Whether what was read last is one character, which a hyphen can make the start of a range.</summary>
        public bool CanStartRange { get; private set; }

        /// <summary>Takes the last character for the start of a range.</summary>
        public void StartRange() => (isInRange, CanStartRange) = (true, false);

        /// <summary>Adds a character, or the range that ends with it.</summary>
        /// <returns>False when that range would run backwards.</returns>
        public bool AddCharacter(int codePoint)
        {
            CanStartRange = !isInRange;
            if (!isInRange)
            {
                ranges.Add((codePoint, codePoint));
                return true;
            }

            isInRange = false;
            ranges[^1] = (ranges[^1].First, codePoint);
            return ranges[^1].First <= codePoint;
        }

        /// <summary>Adds a class.</summary>
        /// <returns>False when a range would end with it.</returns>
        public bool AddClass(CharacterClass characters)
        {
            classes.Add(characters);
            CanStartRange = false;
            return !isInRange;
        }

        public CharacterClass ToClass()
        {
            CharacterSet written = CharacterSet.Of(ranges.SelectMany(LeaveOutSurrogates));
            CharacterSet folded = flags.IgnoresCase ? Pcre2Characters.Fold(written, flags.IsUnicode, flags.IsCaselessRestricted) : written;
            return classes.Count == 0 ? CharacterClass.Of(folded) : CharacterClass.Union([.. classes, CharacterClass.Of(folded)]);
        }

        private static IEnumerable<(int First, int Last)> LeaveOutSurrogates((int First, int Last) range) =>
            range is { First: < 0xD800, Last: > 0xDFFF } ? [(range.First, 0xD7FF), (0xE000, range.Last)] : [range];
    }
}
