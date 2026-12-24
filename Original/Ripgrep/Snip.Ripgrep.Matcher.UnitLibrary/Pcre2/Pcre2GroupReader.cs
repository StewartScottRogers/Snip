namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads what starts with a parenthesis.</summary>
/// <param name="cursor">Where the pattern is read.</param>
/// <param name="table">The pattern's groups.</param>
/// <param name="checks">What is checked once all is read.</param>
/// <param name="references">Reads what names a group.</param>
/// <param name="readBranches">Reads alternatives up to a closing parenthesis, with an action to call before each.</param>
internal sealed class Pcre2GroupReader(
    Pcre2Cursor cursor, Pcre2GroupTable table, Pcre2Checks checks, Pcre2ReferenceReader references, Func<Pcre2Flags, Action, List<Pcre2Node>> readBranches)
{
    private const int DeepestNesting = 250;

    private static readonly Dictionary<string, Pcre2GroupKind> AlphaAssertions = new(StringComparer.Ordinal)
    {
        ["atomic"] = Pcre2GroupKind.Atomic,
        ["pla"] = Pcre2GroupKind.LookAhead,
        ["positive_lookahead"] = Pcre2GroupKind.LookAhead,
        ["nla"] = Pcre2GroupKind.NegativeLookAhead,
        ["negative_lookahead"] = Pcre2GroupKind.NegativeLookAhead,
        ["plb"] = Pcre2GroupKind.LookBehind,
        ["positive_lookbehind"] = Pcre2GroupKind.LookBehind,
        ["nlb"] = Pcre2GroupKind.NegativeLookBehind,
        ["negative_lookbehind"] = Pcre2GroupKind.NegativeLookBehind,
    };

    private static readonly Dictionary<char, Pcre2GroupKind> KindsByMark = new()
    {
        ['>'] = Pcre2GroupKind.Atomic,
        ['='] = Pcre2GroupKind.LookAhead,
        ['!'] = Pcre2GroupKind.NegativeLookAhead,
    };

    private static readonly HashSet<string> UnsupportedAlphaAssertions = new(StringComparer.Ordinal)
    {
        "napla", "non_atomic_positive_lookahead", "naplb", "non_atomic_positive_lookbehind", "sr", "script_run", "asr", "atomic_script_run", "scs", "scan_substring",
    };

    // The first five make PCRE2 give up matches in ways .NET has not.
    private static readonly HashSet<string> Verbs = new(StringComparer.Ordinal) { "ACCEPT", "COMMIT", "PRUNE", "SKIP", "THEN", "MARK", "F", "FAIL" };
    private static readonly HashSet<string> Marks = new(StringComparer.Ordinal) { string.Empty, "MARK" };
    private static readonly HashSet<string> Failures = new(StringComparer.Ordinal) { "F", "FAIL" };

    private static readonly string[] LookArounds = ["(?=", "(?!", "(?<=", "(?<!"];
    private static readonly string[] UnsupportedConditions = ["VERSION>", "VERSION=", "R&"];

    private int depth;
    private int lookAroundDepth;

    /// <summary>Whether what is read now is in a look-around.</summary>
    public bool IsInLookAround => lookAroundDepth > 0;

    /// <summary>Reads a group, a setting, a verb or a condition, and adds it.</summary>
    /// <param name="parts">What to add it to.</param>
    /// <param name="flags">The settings, which it can change for what follows.</param>
    /// <returns>Whether a quantifier can follow it.</returns>
    public bool Read(List<Pcre2Node> parts, ref Pcre2Flags flags)
    {
        int start = cursor.Index++;
        if (cursor.Current == '*' && cursor.Peek(1) != ')')
        {
            cursor.Index++;
            return ReadStarred(parts, start, flags);
        }

        if (!cursor.Take("?"))
        {
            parts.Add(ReadPlain(flags));
            return true;
        }

        if (cursor.Current == 'C')
        {
            new Pcre2CalloutReader(cursor).Skip();
            return false;
        }

        if (IsAtOptions())
        {
            return ReadOptions(parts, ref flags);
        }

        parts.Add(ReadMarked(start, flags));
        return true;
    }

    private Pcre2Group ReadPlain(Pcre2Flags flags) => ReadBody(Pcre2GroupKind.Plain, flags.CapturesNamedOnly ? 0 : table.Open(), flags);

    /// <summary>Reads letters that change settings, and the group they are for if there is one.</summary>
    /// <returns>Whether there is.</returns>
    private bool ReadOptions(List<Pcre2Node> parts, ref Pcre2Flags flags)
    {
        flags = new Pcre2OptionReader(cursor, checks).Read(flags, out Pcre2Flags? inGroup);
        if (inGroup is not Pcre2Flags inside)
        {
            return false;
        }

        parts.Add(ReadBody(Pcre2GroupKind.Plain, 0, inside));
        return true;
    }

    /// <summary>Whether letters that change settings are next, or what is no known kind of group and is refused as such.</summary>
    private bool IsAtOptions() => cursor.Current == '-' ? !char.IsAsciiDigit(cursor.Peek(1)) : !"|>=!<'P(R+&[*0123456789".Contains(cursor.Current);

    /// <summary>Reads what the characters after <c>(?</c> make a special group.</summary>
    private Pcre2Node ReadMarked(int start, Pcre2Flags flags)
    {
        char mark = cursor.Pattern[cursor.Index++];
        if (KindsByMark.TryGetValue(mark, out Pcre2GroupKind kind))
        {
            return ReadBody(kind, 0, flags);
        }

        switch (mark)
        {
            case '|':
                return ReadBranchReset(flags);
            case '*':
                return ReadNonAtomic(start, Pcre2GroupKind.LookAhead, flags);
            case '<':
                return ReadAfterLess(start, flags);
            default:
                return ReadReference(mark, start, flags);
        }
    }

    private Pcre2Node ReadReference(char mark, int start, Pcre2Flags flags)
    {
        if (mark == 'P')
        {
            return ReadPython(flags);
        }

        if (mark == '\'')
        {
            return ReadBody(Pcre2GroupKind.Plain, table.OpenNamed('\'', flags.IsUnicode), flags);
        }

        if (mark == '&')
        {
            return references.CallByName(')', flags);
        }

        if (mark == '[')
        {
            throw Pcre2Fault.Unsupported(cursor.Pattern, start, "extended character classes").ToException();
        }

        cursor.Index--;
        return mark == '(' ? ReadConditional(start, flags) : references.CallByNumber();
    }

    private Pcre2Group ReadAfterLess(int start, Pcre2Flags flags)
    {
        if (cursor.Take("="))
        {
            return ReadLookBehind(start, Pcre2GroupKind.LookBehind, flags);
        }

        if (cursor.Take("!"))
        {
            return ReadLookBehind(start, Pcre2GroupKind.NegativeLookBehind, flags);
        }

        return cursor.Take("*")
            ? ReadNonAtomic(start, Pcre2GroupKind.LookBehind, flags)
            : ReadBody(Pcre2GroupKind.Plain, table.OpenNamed('>', flags.IsUnicode), flags);
    }

    private Pcre2Group ReadNonAtomic(int start, Pcre2GroupKind kind, Pcre2Flags flags)
    {
        checks.AddUnsupported(start, "non-atomic look-around");
        return kind == Pcre2GroupKind.LookBehind ? ReadLookBehind(start, kind, flags) : ReadBody(kind, 0, flags);
    }

    private Pcre2Node ReadPython(Pcre2Flags flags)
    {
        if (cursor.Take("<"))
        {
            return ReadBody(Pcre2GroupKind.Plain, table.OpenNamed('>', flags.IsUnicode), flags);
        }

        if (cursor.Take("="))
        {
            return references.ReferByName(')', flags);
        }

        cursor.Require(cursor.Take(">"), "unrecognized character after (?P");
        return references.CallByName(')', flags);
    }

    private Pcre2Group ReadLookBehind(int index, Pcre2GroupKind kind, Pcre2Flags flags)
    {
        Pcre2Group read = ReadBody(kind, 0, flags);
        checks.AddLookBehind(index, read);
        return read;
    }

    /// <summary>Reads alternatives in each of which the groups are numbered from the same number.</summary>
    private Pcre2Group ReadBranchReset(Pcre2Flags flags)
    {
        checks.AddBranchReset();
        int first = table.Count;
        int last = first;
        Pcre2Group read = ReadBody(Pcre2GroupKind.Plain, 0, flags, () =>
        {
            last = Math.Max(last, table.Count);
            table.Count = first;
        });
        table.Count = Math.Max(last, table.Count);
        return read;
    }

    private Pcre2Group ReadBody(Pcre2GroupKind kind, int number, Pcre2Flags flags, Action? startBranch = null)
    {
        int looksAround = kind is Pcre2GroupKind.Plain or Pcre2GroupKind.Atomic ? 0 : 1;
        lookAroundDepth += looksAround;
        Pcre2Group read = checks.AddGroup(new Pcre2Group(kind, number, ReadInside(flags, startBranch ?? (() => { }))));
        lookAroundDepth -= looksAround;
        return read;
    }

    private List<Pcre2Node> ReadInside(Pcre2Flags flags, Action startBranch)
    {
        depth++;
        cursor.Require(depth <= DeepestNesting, "parentheses are too deeply nested");
        List<Pcre2Node> branches = readBranches(flags, startBranch);
        cursor.Require(cursor.Take(")"), Pcre2Reasons.MissingParenthesis);
        depth--;
        return branches;
    }

    /// <summary>Reads what follows <c>(*</c>: a verb, or a group that a word names.</summary>
    private bool ReadStarred(List<Pcre2Node> parts, int start, Pcre2Flags flags)
    {
        int nameStart = cursor.Index;
        string name = cursor.TakeWhile(character => char.IsAsciiLetterOrDigit(character) || character == '_');
        if (name.Length > 0 && char.IsAsciiLetterLower(name[0]))
        {
            parts.Add(ReadAlphaAssertion(name, nameStart, flags));
            return true;
        }

        cursor.Require(cursor.Current is ')' or ':', Pcre2Reasons.UnknownVerb);
        ReadVerb(parts, name, start, flags);
        return false;
    }

    private Pcre2Group ReadAlphaAssertion(string name, int nameStart, Pcre2Flags flags)
    {
        bool isSupported = AlphaAssertions.TryGetValue(name, out Pcre2GroupKind kind);
        cursor.Require(cursor.Current == ':' && (isSupported || UnsupportedAlphaAssertions.Contains(name)), Pcre2Reasons.UnknownAlphaAssertion);
        if (!isSupported)
        {
            cursor.RefuseUnsupported(nameStart - 2, $"(*{name}:...)");
        }

        cursor.Index++;
        return kind is Pcre2GroupKind.LookBehind or Pcre2GroupKind.NegativeLookBehind
            ? ReadLookBehind(nameStart, kind, flags)
            : ReadBody(kind, 0, flags);
    }

    private void ReadVerb(List<Pcre2Node> parts, string name, int start, Pcre2Flags flags)
    {
        bool isMark = Marks.Contains(name);
        cursor.Require(Verbs.Contains(name) || (isMark && cursor.Current == ':'), Pcre2Reasons.UnknownVerb);
        string argument = cursor.TakeWhile(character => character != ')');
        cursor.Require(!isMark || argument.Length > 1, "(*MARK) must have an argument");
        cursor.Require(cursor.Take(")"), Pcre2Reasons.MissingParenthesis);
        AddVerb(parts, name, start, flags);
    }

    private void AddVerb(List<Pcre2Node> parts, string name, int start, Pcre2Flags flags)
    {
        if (Failures.Contains(name))
        {
            parts.Add(new Pcre2Position(Pcre2PositionKind.Nowhere, flags));
        }
        else if (!Marks.Contains(name))
        {
            checks.AddUnsupported(start, $"(*{name})");
        }
    }

    /// <summary>Reads a conditional group, whose condition is next with its parentheses.</summary>
    private Pcre2Conditional ReadConditional(int start, Pcre2Flags flags)
    {
        int conditionStart = cursor.Index;
        Pcre2GroupReference? group = null;
        Pcre2Node? lookAround = null;
        bool isDefinition = false;
        if ("?*".Contains(cursor.Peek(1)))
        {
            lookAround = ReadCondition(flags);
        }
        else
        {
            cursor.Index++;
            group = ReadGroupCondition(flags, out isDefinition);
        }

        List<Pcre2Node> branches = ReadInside(flags, () => { });
        if (isDefinition)
        {
            CheckBranches(branches, 1, conditionStart + 1, "DEFINE subpattern contains more than one branch");
        }
        else
        {
            CheckBranches(branches, 2, lookAround is null ? start : checks.LastReferenceIndex, "conditional subpattern contains more than two branches");
        }

        return new Pcre2Conditional(group, lookAround, branches);
    }

    private void CheckBranches(List<Pcre2Node> branches, int most, int index, string reason)
    {
        if (branches.Count > most)
        {
            checks.AddFault(index, reason);
        }
    }

    private Pcre2Node ReadCondition(Pcre2Flags flags)
    {
        int start = cursor.Index;
        if (cursor.IsAt("(?C"))
        {
            cursor.RefuseUnsupported(start, "callouts in conditions");
        }

        Pcre2Node? read = IsAtLookAround() ? ReadLookAround(flags) : null;
        if (read is not Pcre2Group { IsLookAround: true })
        {
            // (*atomic:...) is found to be none only after its name.
            cursor.Refuse(read is null ? start : start + "(*atomic".Length, "atomic assertion expected after (?( or (?(?C)");
        }

        return read;
    }

    private bool IsAtLookAround() => (cursor.IsAt("(*") && char.IsAsciiLetterLower(cursor.Peek(2))) || Array.Exists(LookArounds, cursor.IsAt);

    private Pcre2Node ReadLookAround(Pcre2Flags flags)
    {
        List<Pcre2Node> read = [];
        Read(read, ref flags);
        return read[0];
    }

    /// <summary>Reads a condition that names a group; null for one that is never true.</summary>
    private Pcre2GroupReference? ReadGroupCondition(Pcre2Flags flags, out bool isDefinition)
    {
        isDefinition = cursor.Take("DEFINE)");
        if (isDefinition)
        {
            return null;
        }

        if (table.IsAtNumber())
        {
            return ReadNumberCondition();
        }

        if (Array.Exists(UnsupportedConditions, cursor.IsAt))
        {
            cursor.RefuseUnsupported(cursor.Index, "conditions on a version or on recursion");
        }

        return ReadNameCondition(flags);
    }

    private Pcre2GroupReference ReadNumberCondition()
    {
        int? number = table.ReadNumber();
        cursor.Require(number > 0, Pcre2Reasons.NoSuchGroup);
        Pcre2GroupReference numbered = checks.AddReference(new Pcre2GroupReference(cursor.Index - 2, number.Value, string.Empty));
        cursor.Require(cursor.Take(")"), "missing closing parenthesis for condition");
        return numbered;
    }

    private Pcre2GroupReference ReadNameCondition(Pcre2Flags flags)
    {
        char end = cursor.Current switch { '<' => '>', '\'' => '\'', _ => ')' };
        cursor.Index += end == ')' ? 0 : 1;
        (int index, string name) = table.ReadName(end, flags.IsUnicode);
        cursor.Require(end == ')' || cursor.Take(")"), "missing closing parenthesis for condition");

        // Without a group of that name R asks whether the pattern is in a call of itself, which it never is here.
        return checks.AddReference(new Pcre2GroupReference(index, 0, name) { MayBeMissing = end == ')' && name == "R" });
    }
}
