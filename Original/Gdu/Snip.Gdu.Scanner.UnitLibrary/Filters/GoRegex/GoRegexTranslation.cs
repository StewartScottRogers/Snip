namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>
/// Reads a pattern with Go's <c>regexp/syntax</c> parser rules (<c>regexp.Compile</c>'s Perl flags, Go 1.27) and writes a
/// .NET pattern that matches the same text, so RE2's syntax is accepted and refused as gdu's is, with Go's error texts.
/// Captures become plain groups, <c>^</c> and <c>$</c> anchor the whole text unless <c>(?m)</c>, <c>\d</c>, <c>\s</c>,
/// <c>\w</c> and <c>\b</c> are ASCII, and <c>.</c> and every class match one whole code point.
/// </summary>
internal sealed class GoRegexTranslation
{
    private const string WordClass = "[0-9A-Za-z_]";

    // Go's zero-width escapes; \b and \B use Go's ASCII word characters.
    private static readonly Dictionary<char, string> Assertions = new()
    {
        ['A'] = @"\A",
        ['z'] = @"\z",
        ['b'] = $"(?:(?<={WordClass})(?!{WordClass})|(?<!{WordClass})(?={WordClass}))",
        ['B'] = $"(?:(?<={WordClass})(?={WordClass})|(?<!{WordClass})(?!{WordClass}))",
    };

    private readonly string _pattern;
    private readonly Stack<OpenGroup> _groups = new();
    private int _position;
    private Modes _modes;
    private int _lastRepeatStart = -1;

    private GoRegexTranslation(string pattern) => _pattern = pattern;

    private enum FlagStep
    {
        ReadOn,
        Finished,
        Refused,
    }

    [Flags]
    private enum Modes
    {
        None = 0,
        FoldCase = 1,
        DotMatchesNewline = 2,
        MultiLine = 4,
        NonGreedy = 8,
    }

    /// <summary>Translates a Go pattern into .NET.</summary>
    /// <param name="pattern">The pattern, in Go's syntax.</param>
    /// <returns>The .NET pattern.</returns>
    /// <exception cref="GoRegexSyntaxException">Go refuses the pattern; the message is Go's.</exception>
    /// <exception cref="NotSupportedException">The pattern names a Unicode script class, which Snip cannot match yet.</exception>
    public static string ToDotNet(string pattern) => new GoRegexTranslation(pattern).Parse().DotNet;

    private GoRegexNode Parse()
    {
        _groups.Push(new OpenGroup(_modes));
        while (_position < _pattern.Length)
        {
            int start = _position;
            bool repeated = ParseToken();
            _lastRepeatStart = repeated ? start : -1;
        }

        if (_groups.Count != 1)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.MissingParenthesis, _pattern);
        }

        return _groups.Pop().Close();
    }

    private bool ParseToken()
    {
        char character = _pattern[_position];
        if ("*+?{".Contains(character, StringComparison.Ordinal))
        {
            return ParseRepeat(character);
        }

        ParseStructure(character);
        return false;
    }

    private void ParseStructure(char character)
    {
        switch (character)
        {
            case '(':
                ParseOpenParenthesis();
                break;
            case ')':
                ParseCloseParenthesis();
                break;
            case '|':
                _groups.Peek().StartAlternative();
                _position++;
                break;
            default:
                ParseAtom(character);
                break;
        }
    }

    private void ParseAtom(char character)
    {
        switch (character)
        {
            case '[':
                Push(GoRegexClassParser.ParseBracket(_pattern, ref _position, Has(Modes.FoldCase)));
                break;
            case '\\':
                ParseEscape();
                break;
            case '^' or '$':
                PushLeaf(Anchor(character), 1);
                break;
            case '.':
                _position++;
                Push(AnyCharacter());
                break;
            default:
                PushLiteral(GoRegexEscape.NextRune(_pattern, _position));
                break;
        }
    }

    private string Anchor(char character) => (character, Has(Modes.MultiLine)) switch
    {
        ('^', true) => "(?m:^)",
        ('^', false) => @"\A",
        (_, true) => "(?m:$)",
        _ => @"\z",
    };

    private GoRegexRuneSet AnyCharacter() =>
        GoRegexRuneSet.Of(Has(Modes.DotMatchesNewline) ? [(0, GoRegexRuneSet.MaxRune)] : [(0, 9), (11, GoRegexRuneSet.MaxRune)]);

    private bool ParseRepeat(char operation)
    {
        int before = _position;
        if (operation != '{')
        {
            ApplyRepeat(before, before + 1, operation == '+' ? 1 : 0, operation == '?' ? 1 : -1, counted: false);
            return true;
        }

        if (!GoRegexRepeatCount.TryParse(_pattern, before, out int least, out int most, out int after))
        {
            PushLiteral(('{', 1));
            return false;
        }

        if (!IsValidCount(least, most))
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidRepeatSize, _pattern[before..after]);
        }

        ApplyRepeat(before, after, least, most, counted: true);
        return true;
    }

    private static bool IsValidCount(int least, int most) =>
        least is >= 0 and <= 1000 && most <= 1000 && (most < 0 || least <= most);

    private void ApplyRepeat(int before, int after, int minimum, int maximum, bool counted)
    {
        bool questionMark = after < _pattern.Length && _pattern[after] == '?';
        after += questionMark ? 1 : 0;
        List<GoRegexNode> sequence = RepeatableSequence(before, after);
        string quantifier = Quantifier(minimum, maximum, counted) + (questionMark != Has(Modes.NonGreedy) ? "?" : string.Empty);
        GoRegexNode repeat = GoRegexNode.Repeat(sequence[^1], quantifier, minimum, maximum, counted);
        sequence[^1] = repeat;
        if (!IsWithinNestingLimit(repeat, minimum, maximum, counted))
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidRepeatSize, _pattern[before..after]);
        }

        _position = after;
    }

    private List<GoRegexNode> RepeatableSequence(int before, int after)
    {
        if (_lastRepeatStart >= 0)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidRepeatOperator, _pattern[_lastRepeatStart..after]);
        }

        List<GoRegexNode> sequence = _groups.Peek().Sequence;
        return sequence.Count > 0
            ? sequence
            : throw new GoRegexSyntaxException(GoRegexSyntaxException.MissingRepeatArgument, _pattern[before..after]);
    }

    // Go checks repeatIsValid only for a {n,m} count with n or m at least 2.
    private static bool IsWithinNestingLimit(GoRegexNode repeat, int minimum, int maximum, bool counted) =>
        !counted || Math.Max(minimum, maximum) < 2 || repeat.RepeatIsValid(1000);

    private static string Quantifier(int minimum, int maximum, bool counted)
    {
        if (!counted)
        {
            return minimum == 1 ? "+" : maximum < 0 ? "*" : "?";
        }

        return maximum < 0 ? $"{{{minimum},}}" : minimum == maximum ? $"{{{minimum}}}" : $"{{{minimum},{maximum}}}";
    }

    private void ParseOpenParenthesis()
    {
        if (_position + 1 < _pattern.Length && _pattern[_position + 1] == '?')
        {
            ParseGroupFlags();
            return;
        }

        _groups.Push(new OpenGroup(_modes));
        _position++;
    }

    private void ParseCloseParenthesis()
    {
        if (_groups.Count < 2)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.UnexpectedParenthesis, _pattern);
        }

        OpenGroup closed = _groups.Pop();
        _modes = closed.Modes;
        _groups.Peek().Sequence.Add(closed.Close());
        _position++;
    }

    private void ParseGroupFlags()
    {
        string rest = _pattern[_position..];
        if (StartsNamedCapture(rest))
        {
            ParseNamedCapture(rest);
            return;
        }

        FlagScan scan = new();
        int index = 2;
        FlagStep step = FlagStep.ReadOn;
        int character = 0;
        while (step == FlagStep.ReadOn && index < rest.Length)
        {
            (character, int length) = GoRegexEscape.NextRune(rest, index);
            index += length;
            step = scan.Read(character);
        }

        if (step != FlagStep.Finished)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidPerlOperator, rest[..index]);
        }

        OpenFlagGroup(character == ':', scan.Apply(_modes), index);
    }

    private static bool StartsNamedCapture(string rest) =>
        rest.StartsWith("(?P<", StringComparison.Ordinal) ? rest.Length > 4 : rest.StartsWith("(?<", StringComparison.Ordinal) && rest.Length > 3;

    private void OpenFlagGroup(bool opensGroup, Modes modes, int length)
    {
        if (opensGroup)
        {
            _groups.Push(new OpenGroup(_modes));
        }

        _modes = modes;
        _position += length;
    }

    private static Modes FlagOf(int character) => character switch
    {
        'i' => Modes.FoldCase,
        'm' => Modes.MultiLine,
        's' => Modes.DotMatchesNewline,
        'U' => Modes.NonGreedy,
        _ => Modes.None,
    };

    private void ParseNamedCapture(string rest)
    {
        int end = rest.IndexOf('>', StringComparison.Ordinal);
        if (end < 0)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidNamedCapture, rest);
        }

        int nameStart = rest[2] == 'P' ? 4 : 3;
        string name = rest[nameStart..end];
        if (name.Length == 0 || !name.All(character => character == '_' || char.IsAsciiLetterOrDigit(character)))
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidNamedCapture, rest[..(end + 1)]);
        }

        _groups.Push(new OpenGroup(_modes));
        _position += end + 1;
    }

    private void ParseEscape()
    {
        if (TryParseAssertionEscape())
        {
            return;
        }

        bool fold = Has(Modes.FoldCase);
        if (GoRegexClassParser.TryUnicodeClass(_pattern, ref _position, fold, out GoRegexRuneSet set)
            || GoRegexClassParser.TryPerlClass(_pattern, ref _position, fold, out set))
        {
            Push(set);
            return;
        }

        int rune = GoRegexEscape.Parse(_pattern, ref _position);
        PushLiteral((rune, 0));
    }

    private bool TryParseAssertionEscape()
    {
        char letter = _position + 1 < _pattern.Length ? _pattern[_position + 1] : '\0';
        if (Assertions.TryGetValue(letter, out string? dotNet))
        {
            PushLeaf(dotNet, 2);
            return true;
        }

        return letter switch
        {
            'C' => throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidEscape, @"\C"),
            'Q' => ParseQuotedLiterals(),
            _ => false,
        };
    }

    private bool ParseQuotedLiterals()
    {
        int start = _position + 2;
        int end = _pattern.IndexOf(@"\E", start, StringComparison.Ordinal);
        int stop = end < 0 ? _pattern.Length : end;
        for (int index = start; index < stop;)
        {
            (int rune, int length) = GoRegexEscape.NextRune(_pattern, index);
            index += length;
            AddLiteral(rune);
        }

        _position = end < 0 ? _pattern.Length : end + 2;
        return true;
    }

    private void PushLiteral((int Rune, int Length) literal)
    {
        _position += literal.Length;
        AddLiteral(literal.Rune);
    }

    private void AddLiteral(int rune)
    {
        GoRegexRuneSet single = GoRegexRuneSet.Single(rune);
        Push(Has(Modes.FoldCase) ? single.Fold() : single);
    }

    private void Push(GoRegexRuneSet set) => _groups.Peek().Sequence.Add(GoRegexNode.Leaf(set.ToDotNet()));

    private void PushLeaf(string dotNet, int length)
    {
        _groups.Peek().Sequence.Add(GoRegexNode.Leaf(dotNet));
        _position += length;
    }

    private bool Has(Modes mode) => (_modes & mode) != 0;

    /// <summary>A group still open: the modes in force where it opened, and its alternatives so far.</summary>
    private sealed class OpenGroup(Modes modes)
    {
        private readonly List<IReadOnlyList<GoRegexNode>> _alternatives = [];

        public Modes Modes { get; } = modes;

        public List<GoRegexNode> Sequence { get; private set; } = [];

        public void StartAlternative()
        {
            _alternatives.Add(Sequence);
            Sequence = [];
        }

        public GoRegexNode Close()
        {
            StartAlternative();
            return GoRegexNode.Group(_alternatives);
        }
    }

    /// <summary>Go's flag loop in <c>parsePerlFlags</c>: <c>(?i)</c>, <c>(?s-m:</c> and the like.</summary>
    private sealed class FlagScan
    {
        private Modes _set;
        private Modes _cleared;
        private bool _negating;
        private bool _sawFlag;

        /// <summary>Reads one character after <c>(?</c>.</summary>
        /// <returns>Whether to read on, the flags ended at a valid <c>:</c> or <c>)</c>, or Go refuses the character.</returns>
        public FlagStep Read(int character)
        {
            Modes flag = FlagOf(character);
            if (flag != Modes.None)
            {
                AddFlag(flag);
                return FlagStep.ReadOn;
            }

            if (character == '-' && !_negating)
            {
                _negating = true;
                _sawFlag = false;
                return FlagStep.ReadOn;
            }

            return IsEnd(character) ? FlagStep.Finished : FlagStep.Refused;
        }

        private void AddFlag(Modes flag)
        {
            if (_negating)
            {
                _cleared |= flag;
            }
            else
            {
                _set |= flag;
            }

            _sawFlag = true;
        }

        private bool IsEnd(int character) => (character == ':' || character == ')') && (!_negating || _sawFlag);

        public Modes Apply(Modes modes) => (modes | _set) & ~_cleared;
    }
}
