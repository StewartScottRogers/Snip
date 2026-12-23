namespace Snip.GoRegex;

/// <summary>
/// Reads a pattern with Go's <c>regexp/syntax</c> parser rules and <c>regexp.Compile</c>'s flags, left to right, so what is
/// refused, the message and the part of the pattern it quotes are Go's.
/// </summary>
internal sealed class GoRegexParser
{
    private static readonly Dictionary<char, GoRegexAssertion> Assertions = new()
    {
        ['A'] = GoRegexAssertion.TextStart,
        ['z'] = GoRegexAssertion.TextEnd,
        ['b'] = GoRegexAssertion.WordBoundary,
        ['B'] = GoRegexAssertion.NoWordBoundary,
    };

    private readonly string _pattern;
    private readonly GoRegexVersion _version;
    private readonly List<string> _groupNames = [string.Empty];
    private readonly Stack<OpenGroup> _groups = new();
    private int _position;
    private Modes _modes;
    private int _lastRepeatStart = -1;

    /// <summary>Initializes a new instance of the <see cref="GoRegexParser"/> class.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="version">The Go release whose rules apply.</param>
    public GoRegexParser(string pattern, GoRegexVersion version)
    {
        _pattern = pattern;
        _version = version;
    }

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

    /// <summary>Gets each group's name, the whole match first; empty for one without a name.</summary>
    public IReadOnlyList<string> GroupNames => _groupNames;

    /// <summary>Parses the pattern; call it once.</summary>
    /// <returns>The parsed pattern.</returns>
    /// <exception cref="GoRegexSyntaxException">Go refuses the pattern; the message is Go's.</exception>
    public GoRegexNode Parse()
    {
        _groups.Push(new OpenGroup(_modes, null));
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

        return Checked(_groups.Pop().Close());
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
                _ = Checked(_groups.Peek().StartAlternative());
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
                Push(GoRegexClassParser.ParseBracket(_pattern, ref _position, Has(Modes.FoldCase), _version));
                break;
            case '\\':
                ParseEscape();
                break;
            case '^' or '$':
                PushAssertion(Anchor(character), 1);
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

    private GoRegexAssertion Anchor(char character) => (character, Has(Modes.MultiLine)) switch
    {
        ('^', true) => GoRegexAssertion.LineStart,
        ('^', false) => GoRegexAssertion.TextStart,
        (_, true) => GoRegexAssertion.LineEnd,
        _ => GoRegexAssertion.TextEnd,
    };

    private GoRegexRuneSet AnyCharacter() =>
        GoRegexRuneSet.Of(Has(Modes.DotMatchesNewline) ? [(0, GoRegexRuneSet.MaxRune)] : [(0, 9), (11, GoRegexRuneSet.MaxRune)]);

    private bool ParseRepeat(char operation)
    {
        int before = _position;
        if (operation != '{')
        {
            ApplyRepeat(before, before + 1, operation == '+' ? 1 : 0, operation == '?' ? 1 : -1);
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

        ApplyRepeat(before, after, least, most);
        return true;
    }

    private static bool IsValidCount(int least, int most) =>
        least is >= 0 and <= 1000 && most <= 1000 && (most < 0 || least <= most);

    private void ApplyRepeat(int before, int after, int minimum, int maximum)
    {
        bool questionMark = after < _pattern.Length && _pattern[after] == '?';
        after += questionMark ? 1 : 0;
        List<GoRegexNode> sequence = RepeatableSequence(before, after);
        GoRegexNode repeat = GoRegexNode.Repeat(sequence[^1], minimum, maximum, greedy: questionMark == Has(Modes.NonGreedy));
        sequence[^1] = Checked(repeat);
        if (!repeat.IsWithinCopyLimit)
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

    private void ParseOpenParenthesis()
    {
        if (_position + 1 < _pattern.Length && _pattern[_position + 1] == '?')
        {
            ParseGroupFlags();
            return;
        }

        OpenCapture(string.Empty);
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
        _groups.Peek().Sequence.Add(Checked(closed.Close()));
        _position++;
    }

    private void ParseGroupFlags()
    {
        if (StartsNamedCapture())
        {
            ParseNamedCapture();
            return;
        }

        FlagScan scan = new();
        int index = _position + 2;
        FlagStep step = FlagStep.ReadOn;
        int character = 0;
        while (step == FlagStep.ReadOn && index < _pattern.Length)
        {
            (character, int length) = GoRegexEscape.NextRune(_pattern, index);
            index += length;
            step = scan.Read(character);
        }

        if (step != FlagStep.Finished)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidPerlOperator, _pattern[_position..index]);
        }

        OpenFlagGroup(character == ':', scan.Apply(_modes), index);
    }

    private bool StartsNamedCapture() => (IsAt("(?P<") && _pattern.Length - _position > 4) || (IsAt("(?<") && _pattern.Length - _position > 3);

    private bool IsAt(string text) => string.CompareOrdinal(_pattern, _position, text, 0, text.Length) == 0;

    private void OpenFlagGroup(bool opensGroup, Modes modes, int after)
    {
        if (opensGroup)
        {
            _groups.Push(new OpenGroup(_modes, null));
        }

        _modes = modes;
        _position = after;
    }

    private static Modes FlagOf(int character) => character switch
    {
        'i' => Modes.FoldCase,
        'm' => Modes.MultiLine,
        's' => Modes.DotMatchesNewline,
        'U' => Modes.NonGreedy,
        _ => Modes.None,
    };

    private void ParseNamedCapture()
    {
        int end = _pattern.IndexOf('>', _position);
        if (end < 0)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidNamedCapture, _pattern[_position..]);
        }

        int nameStart = _position + (_pattern[_position + 2] == 'P' ? 4 : 3);
        string name = _pattern[nameStart..end];
        if (name.Length == 0 || !name.All(character => character == '_' || char.IsAsciiLetterOrDigit(character)))
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.InvalidNamedCapture, _pattern[_position..(end + 1)]);
        }

        OpenCapture(name);
        _position = end + 1;
    }

    private void OpenCapture(string name)
    {
        _groups.Push(new OpenGroup(_modes, _groupNames.Count));
        _groupNames.Add(name);
    }

    private void ParseEscape()
    {
        if (TryParseAssertionEscape())
        {
            return;
        }

        bool fold = Has(Modes.FoldCase);
        if (GoRegexClassParser.TryUnicodeClass(_pattern, ref _position, fold, _version, out GoRegexRuneSet set)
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
        if (Assertions.TryGetValue(letter, out GoRegexAssertion assertion))
        {
            PushAssertion(assertion, 2);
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
        Push(Has(Modes.FoldCase) ? GoRegexRuneSet.FoldedSingle(rune) : GoRegexRuneSet.Single(rune));
    }

    private void Push(GoRegexRuneSet set) => _groups.Peek().Sequence.Add(GoRegexNode.Class(set));

    private void PushAssertion(GoRegexAssertion assertion, int length)
    {
        _groups.Peek().Sequence.Add(GoRegexNode.Assert(assertion));
        _position += length;
    }

    // Go checks both limits on each piece as it is made, and quotes the whole pattern.
    private GoRegexNode Checked(GoRegexNode piece)
    {
        if (!piece.IsWithinSizeLimit)
        {
            throw new GoRegexSyntaxException(GoRegexSyntaxException.TooLarge, _pattern);
        }

        return piece.IsWithinHeightLimit ? piece : throw new GoRegexSyntaxException(GoRegexSyntaxException.TooDeep, _pattern);
    }

    private bool Has(Modes mode) => (_modes & mode) != 0;

    /// <summary>A group still open: the modes in force where it opened, its number when it captures, and its alternatives so far.</summary>
    private sealed class OpenGroup(Modes modes, int? number)
    {
        private readonly List<GoRegexNode> _alternatives = [];

        public Modes Modes { get; } = modes;

        public List<GoRegexNode> Sequence { get; private set; } = [];

        /// <summary>Ends the alternative being read and starts the next.</summary>
        /// <returns>The one ended.</returns>
        public GoRegexNode StartAlternative()
        {
            GoRegexNode ended = GoRegexNode.Concatenate(Sequence);
            _alternatives.Add(ended);
            Sequence = [];
            return ended;
        }

        public GoRegexNode Close()
        {
            StartAlternative();
            GoRegexNode choice = GoRegexNode.Alternate(_alternatives);
            return number is int capture ? GoRegexNode.Capture(choice, capture) : choice;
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
