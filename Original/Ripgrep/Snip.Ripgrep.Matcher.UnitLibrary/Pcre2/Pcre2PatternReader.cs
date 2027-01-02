namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads a pattern as PCRE2 10.45 does: alternatives, and the parts one after the other in them.</summary>
internal sealed class Pcre2PatternReader
{
    private const string Spaces = " \t\n\v\f\r";
    private const string UnicodeSpaces = "\u0085\u200E\u200F\u2028\u2029";
    private const string NothingToRepeat = "quantifier does not follow a repeatable item";

    private static readonly Dictionary<char, Pcre2PositionKind> Positions = new()
    {
        ['A'] = Pcre2PositionKind.TextStart,
        ['Z'] = Pcre2PositionKind.TextEndOrLastLineEnd,
        ['z'] = Pcre2PositionKind.TextEnd,
        ['G'] = Pcre2PositionKind.SearchStart,
        ['b'] = Pcre2PositionKind.WordBoundary,
        ['B'] = Pcre2PositionKind.NoWordBoundary,
        ['K'] = Pcre2PositionKind.MatchStart,
    };

    private readonly Pcre2Cursor cursor;
    private readonly Pcre2Checks checks;
    private readonly Pcre2EscapeReader escapes;
    private readonly Pcre2ClassReader classes;
    private readonly Pcre2QuantifierReader quantifiers;
    private readonly Pcre2ReferenceReader references;
    private readonly Pcre2GroupReader groups;

    /// <summary>Creates a reader.</summary>
    /// <param name="cursor">Where the pattern is read.</param>
    /// <param name="table">The pattern's groups.</param>
    /// <param name="checks">What is checked once all is read.</param>
    public Pcre2PatternReader(Pcre2Cursor cursor, Pcre2GroupTable table, Pcre2Checks checks)
    {
        this.cursor = cursor;
        this.checks = checks;
        escapes = new Pcre2EscapeReader(cursor);
        classes = new Pcre2ClassReader(cursor, escapes);
        quantifiers = new Pcre2QuantifierReader(cursor);
        references = new Pcre2ReferenceReader(cursor, table, checks);
        groups = new Pcre2GroupReader(cursor, table, checks, references, ReadBranches);
    }

    /// <summary>Reads the whole pattern.</summary>
    /// <param name="flags">The settings it starts with.</param>
    public Pcre2Node Read(Pcre2Flags flags)
    {
        IReadOnlyList<Pcre2Node> branches = ReadBranches(flags, () => { });
        cursor.Require(cursor.IsAtEnd, "unmatched closing parenthesis");
        return new Pcre2Group(Pcre2GroupKind.Plain, 0, branches);
    }

    /// <summary>Reads alternatives up to a closing parenthesis or the end.</summary>
    /// <param name="flags">The settings. Those that a pattern changes hold up to the end of the last alternative.</param>
    /// <param name="startBranch">Called before each alternative.</param>
    private List<Pcre2Node> ReadBranches(Pcre2Flags flags, Action startBranch)
    {
        List<Pcre2Node> branches = [];
        do
        {
            startBranch();
            branches.Add(ReadSequence(ref flags));
        }
        while (cursor.Take("|"));
        return branches;
    }

    private Pcre2Sequence ReadSequence(ref Pcre2Flags flags)
    {
        List<Pcre2Node> parts = [];
        bool canRepeat = false;
        while (!IsAtBranchEnd())
        {
            if (SkipNothing(flags))
            {
                continue;
            }

            if (cursor.Take("\\Q"))
            {
                canRepeat = ReadQuoted(parts, flags);
            }
            else if (quantifiers.Read() is { } times)
            {
                Repeat(parts, canRepeat, times, flags);
                canRepeat = false;
            }
            else
            {
                canRepeat = ReadPart(parts, ref flags);
            }
        }

        return new Pcre2Sequence(parts);
    }

    private bool IsAtBranchEnd() => cursor.IsAtEnd || cursor.Current is '|' or ')';

    /// <summary>Repeats the last part.</summary>
    private void Repeat(List<Pcre2Node> parts, bool canRepeat, (int Least, int? Most) times, Pcre2Flags flags)
    {
        if (!canRepeat)
        {
            cursor.Refuse(cursor.Index - 1, NothingToRepeat);
        }

        parts[^1] = checks.AddRepetition(cursor.Index, new Pcre2Repetition(parts[^1], times.Least, times.Most, ReadRepetitionKind(flags)), flags.IsUnicode);
    }

    /// <summary>Skips one thing that means nothing, and through which a quantifier still sees what it repeats.</summary>
    /// <returns>Whether there was one.</returns>
    private bool SkipNothing(Pcre2Flags flags)
    {
        if (cursor.Take("\\E") || cursor.Take("\\Q\\E"))
        {
            return true;
        }

        if (cursor.Take("(?#"))
        {
            cursor.TakeWhile(character => character != ')');
            cursor.Require(cursor.Take(")"), Pcre2Reasons.MissingParenthesis);
            return true;
        }

        return flags.IsExtended && SkipExtended(flags);
    }

    private bool SkipExtended(Pcre2Flags flags)
    {
        if (!cursor.Take("#"))
        {
            return cursor.TakeWhile(character => IsPatternSpace(character, flags)).Length >= 0;
        }

        cursor.TakeWhile(character => character != '\n' && !(flags.EndsLinesWithCarriageReturn && character == '\r'));
        return true;
    }

    private static bool IsPatternSpace(char character, Pcre2Flags flags) =>
        Spaces.Contains(character) || (flags.IsUnicode && UnicodeSpaces.Contains(character));

    /// <summary>Reads literal text up to <c>\E</c> or the end.</summary>
    private bool ReadQuoted(List<Pcre2Node> parts, Pcre2Flags flags)
    {
        while (!cursor.IsAtEnd && !cursor.Take("\\E"))
        {
            parts.Add(Literal(cursor.TakeCodePoint(), flags));
        }

        return true;
    }

    private Pcre2RepetitionKind ReadRepetitionKind(Pcre2Flags flags)
    {
        while (SkipNothing(flags))
        {
        }

        if (cursor.Take("+"))
        {
            return Pcre2RepetitionKind.Possessive;
        }

        return cursor.Take("?") != flags.IsUngreedy ? Pcre2RepetitionKind.Lazy : Pcre2RepetitionKind.Greedy;
    }

    /// <summary>Reads one part.</summary>
    /// <returns>Whether a quantifier can follow it.</returns>
    private bool ReadPart(List<Pcre2Node> parts, ref Pcre2Flags flags)
    {
        switch (cursor.Current)
        {
            case '(':
                return groups.Read(parts, ref flags);
            case '\\':
                return Add(parts, ReadEscape(flags));
            case '[':
                classes.RefusePosixOutsideClass();
                return Add(parts, new Pcre2Character(classes.Read(flags)));
            default:
                return Add(parts, ReadCharacter(flags));
        }
    }

    private Pcre2Node ReadCharacter(Pcre2Flags flags)
    {
        switch (cursor.Current)
        {
            case '.':
                cursor.Index++;
                return new Pcre2Character(flags.IsDotAll ? Pcre2Characters.Any : Pcre2Characters.NoLineEnd(flags.EndsLinesWithCarriageReturn));
            case '^':
                cursor.Index++;
                return new Pcre2Position(Pcre2PositionKind.Circumflex, flags);
            case '$':
                cursor.Index++;
                return new Pcre2Position(Pcre2PositionKind.Dollar, flags);
            default:
                return Literal(cursor.TakeCodePoint(), flags);
        }
    }

    private static bool Add(List<Pcre2Node> parts, Pcre2Node part)
    {
        parts.Add(part);
        return part is not Pcre2Position;
    }

    private static Pcre2Character Literal(int codePoint, Pcre2Flags flags) =>
        new(Pcre2Characters.Literal(codePoint, flags.IgnoresCase, flags.IsUnicode, flags.IsCaselessRestricted));

    private Pcre2Node ReadEscape(Pcre2Flags flags)
    {
        int start = cursor.Index;
        Pcre2Escape escape = escapes.Read(flags);
        if (escape.CodePoint is int codePoint)
        {
            return Literal(codePoint, flags);
        }

        if (escape.Characters is CharacterClass characters)
        {
            return new Pcre2Character(characters);
        }

        return ReadPosition(escape.Letter, flags) ?? ReadOther(escape.Letter, start, flags);
    }

    /// <summary>Refuses <c>\N{name}</c>. After <c>\N</c> a brace can only start a quantifier.</summary>
    private void RefuseNamedCharacter()
    {
        int start = cursor.Index;
        if (cursor.Current == '{' && quantifiers.Read() is null)
        {
            cursor.Refuse(start, Pcre2EscapeReader.NotSupported);
        }

        cursor.Index = start;
    }

    private Pcre2Position? ReadPosition(char letter, Pcre2Flags flags)
    {
        if (!Positions.TryGetValue(letter, out Pcre2PositionKind kind))
        {
            return null;
        }

        if (letter == 'K')
        {
            checks.AddMatchStart(groups.IsInLookAround);
        }

        return new Pcre2Position(kind, flags);
    }

    private Pcre2Node ReadOther(char letter, int start, Pcre2Flags flags)
    {
        if (char.IsAsciiDigit(letter))
        {
            return ReadDigits(flags);
        }

        if (letter == 'N')
        {
            RefuseNamedCharacter();
            return new Pcre2Character(Pcre2Characters.NoLineEnd(flags.EndsLinesWithCarriageReturn));
        }

        if (letter == 'R')
        {
            return new Pcre2LineBreak(flags.IsUnicode);
        }

        return ReadLetter(letter, start, flags);
    }

    private Pcre2Node ReadLetter(char letter, int start, Pcre2Flags flags) => letter switch
    {
        'g' => references.ReadG(flags),
        'k' => references.ReadK(flags),
        'X' => ReadGraphemeCluster(flags),
        _ => ReadUnsupported(start),
    };

    private Pcre2GraphemeCluster ReadGraphemeCluster(Pcre2Flags flags)
    {
        checks.AddBacktracking();
        // A cluster has no greatest length, for which PCRE2 refuses \X in a look-behind.
        return new Pcre2GraphemeCluster(flags.IsUnicode) { HasNoLength = true };
    }

    /// <summary>Reads a backreference such as <c>\1</c>, or a character by its octal number.</summary>
    private Pcre2Node ReadDigits(Pcre2Flags flags)
    {
        cursor.Index--;
        return references.ReadDigits(flags) is Pcre2Node reference ? reference : Literal(escapes.ReadOctal(flags), flags);
    }

    /// <summary><c>\C</c>, which matches one byte of a character.</summary>
    private Pcre2Character ReadUnsupported(int start)
    {
        checks.AddUnsupported(start, "\\C");
        return new Pcre2Character(Pcre2Characters.Any);
    }
}
