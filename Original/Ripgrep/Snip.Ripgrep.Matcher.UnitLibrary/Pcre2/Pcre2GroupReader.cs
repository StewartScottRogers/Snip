using System.Diagnostics.CodeAnalysis;
using System.Globalization;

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
    private const int GreatestVersion = 1000;
    private const int Version = 1046;
    private const string ThreeBranches = "conditional subpattern contains more than two branches";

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

    private static readonly Dictionary<string, Pcre2GroupKind> NonAtomicAssertions = new(StringComparer.Ordinal)
    {
        ["napla"] = Pcre2GroupKind.LookAhead,
        ["non_atomic_positive_lookahead"] = Pcre2GroupKind.LookAhead,
        ["naplb"] = Pcre2GroupKind.LookBehind,
        ["non_atomic_positive_lookbehind"] = Pcre2GroupKind.LookBehind,
    };

    // Whether each is atomic too.
    private static readonly Dictionary<string, bool> ScriptRuns = new(StringComparer.Ordinal)
    {
        ["sr"] = false,
        ["script_run"] = false,
        ["asr"] = true,
        ["atomic_script_run"] = true,
    };

    private static readonly HashSet<string> UnsupportedAlphaAssertions = new(StringComparer.Ordinal) { "scs", "scan_substring" };

    private static readonly Dictionary<string, Pcre2VerbKind> Verbs = new(StringComparer.Ordinal)
    {
        ["ACCEPT"] = Pcre2VerbKind.Accept,
        ["COMMIT"] = Pcre2VerbKind.Commit,
        ["PRUNE"] = Pcre2VerbKind.Prune,
        ["SKIP"] = Pcre2VerbKind.Skip,
        ["THEN"] = Pcre2VerbKind.Then,
        ["MARK"] = Pcre2VerbKind.Mark,
        [string.Empty] = Pcre2VerbKind.Mark,
    };

    private static readonly HashSet<string> Failures = new(StringComparer.Ordinal) { "F", "FAIL" };

    private static readonly string[] LookArounds = ["(?=", "(?!", "(?<=", "(?<!", "(?*", "(?<*"];

    // One for the pattern, which counts what all its extended classes combine.
    private readonly Pcre2ExtendedClassReader extendedClasses = new(cursor, new Pcre2ClassReader(cursor, new Pcre2EscapeReader(cursor)));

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
        flags = new Pcre2OptionReader(cursor).Read(flags, out Pcre2Flags? inGroup);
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

        return mark switch
        {
            '|' => ReadBranchReset(flags),
            '*' => ReadNonAtomic(start, Pcre2GroupKind.LookAhead, flags),
            '<' => ReadAfterLess(start, flags),
            '(' => ReadCondition(start, flags),
            _ => ReadReference(mark, start, flags),
        };
    }

    /// <summary>Reads what follows <c>(?(</c>.</summary>
    private Pcre2Node ReadCondition(int start, Pcre2Flags flags)
    {
        cursor.Index--;
        return cursor.IsAt("(VERSION>") || cursor.IsAt("(VERSION=") ? ReadVersionCondition(flags) : ReadConditional(start, flags);
    }

    private Pcre2Node ReadReference(char mark, int start, Pcre2Flags flags)
    {
        if (mark == 'P')
        {
            return ReadPython(flags);
        }

        if (mark == '\'')
        {
            return ReadNamed('\'', flags);
        }

        if (mark == '&')
        {
            return references.CallByName(')', flags);
        }

        if (mark == '[')
        {
            return extendedClasses.Read(flags);
        }

        cursor.Index--;
        return references.CallByNumber();
    }

    private Pcre2Group ReadNamed(char end, Pcre2Flags flags) =>
        ReadBody(Pcre2GroupKind.Plain, table.OpenNamed(end, flags.IsUnicode, flags.AllowsDuplicateNames), flags);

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
            : ReadNamed('>', flags);
    }

    private Pcre2Group ReadNonAtomic(int start, Pcre2GroupKind kind, Pcre2Flags flags)
    {
        checks.AddBacktracking();
        return kind == Pcre2GroupKind.LookBehind
            ? ReadLookBehind(start, kind, flags, isNonAtomic: true)
            : ReadBody(kind, 0, flags, isNonAtomic: true);
    }

    private Pcre2Node ReadPython(Pcre2Flags flags)
    {
        if (cursor.Take("<"))
        {
            return ReadNamed('>', flags);
        }

        if (cursor.Take("="))
        {
            return references.ReferByName(')', flags);
        }

        cursor.Require(cursor.Take(">"), "unrecognized character after (?P");
        return references.CallByName(')', flags);
    }

    private Pcre2Group ReadLookBehind(int index, Pcre2GroupKind kind, Pcre2Flags flags, bool isNonAtomic = false)
    {
        Pcre2Group read = ReadBody(kind, 0, flags, isNonAtomic: isNonAtomic);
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

    private Pcre2Group ReadBody(Pcre2GroupKind kind, int number, Pcre2Flags flags, Action? startBranch = null, bool isNonAtomic = false)
    {
        int looksAround = kind is Pcre2GroupKind.Plain or Pcre2GroupKind.Atomic ? 0 : 1;
        lookAroundDepth += looksAround;
        Pcre2Group read = checks.AddGroup(new Pcre2Group(kind, number, ReadInside(flags, startBranch ?? (() => { }))) { IsNonAtomic = isNonAtomic });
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
        return ReadVerb(parts, name, flags);
    }

    private Pcre2Group ReadAlphaAssertion(string name, int nameStart, Pcre2Flags flags)
    {
        if (NonAtomicAssertions.TryGetValue(name, out Pcre2GroupKind nonAtomic))
        {
            TakeColon(isKnown: true);
            return ReadNonAtomic(nameStart, nonAtomic, flags);
        }

        if (ScriptRuns.TryGetValue(name, out bool isAtomic))
        {
            return ReadScriptRun(isAtomic, flags);
        }

        return ReadAtomicAssertion(name, nameStart, flags);
    }

    /// <summary>Reads <c>(*atomic:...)</c> or a look-around that a word names, and refuses what else PCRE2 has.</summary>
    private Pcre2Group ReadAtomicAssertion(string name, int nameStart, Pcre2Flags flags)
    {
        bool isSupported = AlphaAssertions.TryGetValue(name, out Pcre2GroupKind kind);
        TakeColon(isSupported || UnsupportedAlphaAssertions.Contains(name));
        if (!isSupported)
        {
            cursor.RefuseUnsupported(nameStart - 2, $"(*{name}:...)");
        }

        return kind is Pcre2GroupKind.LookBehind or Pcre2GroupKind.NegativeLookBehind
            ? ReadLookBehind(nameStart, kind, flags)
            : ReadBody(kind, 0, flags);
    }

    /// <summary>Reads <c>(*script_run:...)</c>, or <c>(*atomic_script_run:...)</c>, which is one with an atomic group in it.</summary>
    private Pcre2Group ReadScriptRun(bool isAtomic, Pcre2Flags flags)
    {
        TakeColon(isKnown: true);
        checks.AddBacktracking();
        List<Pcre2Node> branches = ReadInside(flags, () => { });
        if (isAtomic)
        {
            branches = [checks.AddGroup(new Pcre2Group(Pcre2GroupKind.Atomic, 0, branches))];
        }

        return checks.AddGroup(new Pcre2Group(Pcre2GroupKind.Plain, 0, branches) { IsScriptRun = true });
    }

    private void TakeColon(bool isKnown) => cursor.Require(isKnown && cursor.Take(":"), Pcre2Reasons.UnknownAlphaAssertion);

    /// <summary>Reads a verb and adds it.</summary>
    /// <returns>Whether a quantifier can follow it, which only <c>(*ACCEPT)</c> lets one.</returns>
    private bool ReadVerb(List<Pcre2Node> parts, string name, Pcre2Flags flags)
    {
        // A colon with no name before it can only start a mark.
        cursor.Require(IsVerb(name), Pcre2Reasons.UnknownVerb);
        string argument = cursor.TakeWhile(character => character != ')');
        cursor.Require(argument.Length > 1 || !IsMark(name), "(*MARK) must have an argument");
        cursor.Require(cursor.Take(")"), Pcre2Reasons.MissingParenthesis);
        if (Failures.Contains(name))
        {
            parts.Add(new Pcre2Position(Pcre2PositionKind.Nowhere, flags));
            return false;
        }

        return AddVerb(parts, Verbs[name], argument);
    }

    private bool IsVerb(string name) => Failures.Contains(name) || (Verbs.ContainsKey(name) && (name.Length > 0 || cursor.Current == ':'));

    private static bool IsMark(string name) => Verbs.TryGetValue(name, out Pcre2VerbKind kind) && kind == Pcre2VerbKind.Mark;

    private bool AddVerb(List<Pcre2Node> parts, Pcre2VerbKind kind, string argument)
    {
        parts.Add(new Pcre2Verb(kind, argument.Length > 0 ? argument[1..] : string.Empty));
        if (kind != Pcre2VerbKind.Mark)
        {
            checks.AddBacktracking();
        }

        return kind == Pcre2VerbKind.Accept;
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
            lookAround = ReadAssertionCondition(flags);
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
            CheckBranches(branches, 2, lookAround is null ? start : checks.LastReferenceIndex, ThreeBranches);
        }

        return new Pcre2Conditional(group, lookAround, branches);
    }

    /// <summary>
    /// Reads <c>(?(VERSION&gt;=n.m)yes|no)</c>, which is settled as it is read: a group of the one alternative that is taken. rg 16.0.0's PCRE2
    /// answers as version 10.46.
    /// </summary>
    private Pcre2Group ReadVersionCondition(Pcre2Flags flags)
    {
        bool holds = ReadVersionTest();
        List<Pcre2Node> branches = ReadInside(flags, () => { });
        CheckBranches(branches, 2, checks.LastReferenceIndex, ThreeBranches);
        Pcre2Node taken = holds ? branches[0] : branches.ElementAtOrDefault(1) ?? new Pcre2Sequence([]);
        return checks.AddGroup(new Pcre2Group(Pcre2GroupKind.Plain, 0, [taken]));
    }

    /// <summary>Reads the test of a version and its closing parenthesis.</summary>
    /// <returns>Whether it holds.</returns>
    private bool ReadVersionTest()
    {
        cursor.Index += "(VERSION".Length;
        bool orLater = cursor.Take(">");
        RequireVersion(cursor.Take("="));
        int wanted = (ReadMajorVersion() * 100) + ReadMinorVersion();
        RequireVersion(cursor.Take(")"));
        return orLater ? Version >= wanted : Version == wanted;
    }

    private int ReadMajorVersion()
    {
        string digits = cursor.TakeWhile(char.IsAsciiDigit);
        RequireVersion(int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int major) && major <= GreatestVersion);
        return major;
    }

    /// <summary>Reads what follows the major version: nothing, or a point and one digit, which counts tens, or two.</summary>
    private int ReadMinorVersion()
    {
        if (!cursor.Take("."))
        {
            return 0;
        }

        string digits = cursor.TakeWhile(char.IsAsciiDigit, most: 2);
        RequireVersion(digits.Length > 0);
        return int.Parse(digits.PadRight(2, '0'), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private void RequireVersion([DoesNotReturnIf(false)] bool holds) => cursor.Require(holds, "syntax error or number too big in (?(VERSION condition");

    private void CheckBranches(List<Pcre2Node> branches, int most, int index, string reason)
    {
        if (branches.Count > most)
        {
            checks.AddFault(index, reason);
        }
    }

    private Pcre2Node ReadAssertionCondition(Pcre2Flags flags)
    {
        SkipCallout();
        int start = cursor.Index;
        bool isWord = cursor.IsAt("(*");
        Pcre2Node? read = IsAtLookAround() ? ReadLookAround(flags) : null;
        if (read is not Pcre2Group { IsLookAround: true, IsNonAtomic: false })
        {
            // A word such as (*atomic:...) is found to be none only after it.
            int after = read is not null && isWord ? cursor.Pattern.IndexOf(':', start) - start : 0;
            cursor.Refuse(start + after, "atomic assertion expected after (?( or (?(?C)");
        }

        return read;
    }

    /// <summary>Skips a callout before the assertion of a condition, whose <c>(?</c> opens the condition.</summary>
    private void SkipCallout()
    {
        if (cursor.Take("(?C"))
        {
            cursor.Index--;
            new Pcre2CalloutReader(cursor).Skip();
        }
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

        return cursor.Take("R&") ? ReadCallCondition(flags) : ReadNameCondition(flags);
    }

    private Pcre2GroupReference ReadCallCondition(Pcre2Flags flags)
    {
        (int index, string name) = table.ReadName(')', flags.IsUnicode);
        checks.AddBacktracking();
        return checks.AddReference(new Pcre2GroupReference(index, 0, name) { TestsCall = true });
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

        // Without a group of that name R, R1 and so on ask whether the pattern is in a call.
        return checks.AddReference(new Pcre2GroupReference(index, 0, name) { RecursionNumber = end == ')' ? RecursionNumberOf(name) : null });
    }

    private static int? RecursionNumberOf(string name)
    {
        if (name == "R")
        {
            return -1;
        }

        int number = 0;
        bool isNumbered = name.StartsWith('R') && int.TryParse(name.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out number);
        return isNumbered ? number : null;
    }
}
