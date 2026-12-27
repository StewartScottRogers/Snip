using System.Text;

namespace Snip.Globset;

/// <summary>
/// Reads a glob once from left to right and writes its <see cref="GlobProgram"/>. Open <c>{</c> groups are
/// kept on an explicit stack, so deeply nested globs cannot overflow the call stack.
/// </summary>
internal sealed class GlobCompiler
{
    /// <summary>An open <c>{</c> group: where its current alternate starts, and the jumps that leave its finished ones.</summary>
    private sealed class AlternateGroup
    {
        public int AlternateStart { get; set; }

        public List<int> Exits { get; } = [];
    }

    /// <summary>How many <c>{</c> groups <see cref="GlobRules.Ripgrep16"/> lets be open at once.</summary>
    private const int Ripgrep16MaximumOpenGroups = 100;

    private readonly string _pattern;

    private readonly GlobOptions _options;
    private readonly ByteSet _wildcardBytes;

    private readonly List<GlobInstruction> _instructions = [];
    private readonly Stack<AlternateGroup> _openGroups = new();

    private int _position;

    /// <summary>Where in the pattern the glob, or the alternate being read, starts.</summary>
    private int _sectionStart;

    /// <summary>
    /// Whether a <c>[</c> was read that nothing closes. No later <c>[</c> can be closed either, so each is then a
    /// literal without being read as a class first.
    /// </summary>
    private bool _hasUnclosedClass;

    private GlobCompiler(string pattern, GlobOptions options)
    {
        _pattern = pattern;
        _options = options;
        _wildcardBytes = options.LiteralSeparator ? ByteSet.AllButSlash : ByteSet.All;
    }

    /// <summary>Compiles <paramref name="pattern"/>.</summary>
    /// <exception cref="GlobSyntaxException">The pattern is not a valid glob.</exception>
    public static GlobProgram Compile(string pattern, GlobOptions options) => new GlobCompiler(pattern, options).CompileGlob();

    private GlobProgram CompileGlob()
    {
        if (IsOnlyDoubleStars())
        {
            EmitRepeat(ByteSet.All);
            _position = _pattern.Length;
        }

        while (_position < _pattern.Length)
        {
            CompileNextElement();
        }

        if (_openGroups.Count > 0)
        {
            throw SyntaxError(GlobSyntaxError.UnclosedAlternates);
        }

        Emit(new GlobInstruction(GlobOperation.Match));
        return new GlobProgram([.. _instructions]);
    }

    /// <summary>Whether the glob is nothing but <c>**</c>, once or more with a separator between or after them, which matches every path.</summary>
    private bool IsOnlyDoubleStars()
    {
        int position = 0;
        while (_pattern.AsSpan(position).StartsWith("**"))
        {
            position += 2;
            if (position == _pattern.Length)
            {
                return true;
            }

            if (!IsSeparatorBesideDoubleStar(_pattern[position]))
            {
                return false;
            }

            position++;
        }

        return position > 0 && position == _pattern.Length;
    }

    private bool IsSeparatorBesideDoubleStar(char character) =>
        character == '/' || (character == '\\' && _options.BackslashIsSeparatorBesideDoubleStar);

    private void CompileNextElement()
    {
        switch (_pattern[_position])
        {
            case '?':
                _position++;
                EmitConsume(_wildcardBytes);
                break;
            case '*':
                CompileStar();
                break;
            case '[' when !_hasUnclosedClass:
                _position++;
                CompileClass();
                break;
            default:
                CompileGroupSyntaxOrLiteral();
                break;
        }
    }

    private void CompileGroupSyntaxOrLiteral()
    {
        if (IsAt('{'))
        {
            OpenGroup();
        }
        else if (IsAt('}'))
        {
            CloseGroup();
        }
        else if (_openGroups.Count > 0 && IsAt(','))
        {
            StartNextAlternate();
        }
        else
        {
            CompileLiteral();
        }
    }

    private bool IsAt(char expected) => _position < _pattern.Length && _pattern[_position] == expected;

    private void CompileLiteral()
    {
        if (_options.BackslashEscapes && _pattern[_position] == '\\')
        {
            _position++;
            if (_position == _pattern.Length)
            {
                throw SyntaxError(GlobSyntaxError.DanglingEscape);
            }
        }

        Span<byte> encoded = stackalloc byte[4];
        int length = ReadRune().EncodeToUtf8(encoded);
        foreach (byte value in encoded[..length])
        {
            ByteSet bytes = ByteSet.Of(value);
            FoldCase(bytes);
            EmitConsume(bytes);
        }
    }

    /// <summary>
    /// Compiles <c>**/</c> at the start of a section or after a slash as any number of whole directories, a
    /// section's closing <c>/**</c> as everything below the directory, and any other star as a plain wildcard.
    /// With <see cref="GlobOptions.BackslashIsSeparatorBesideDoubleStar"/> a backslash there counts as a slash.
    /// </summary>
    private void CompileStar()
    {
        if (IsAtAnyDirectories())
        {
            _position += 3;
            EmitAnyDirectories();
        }
        else if (IsAtEverythingBelow())
        {
            _position += 2;
            EmitRepeat(ByteSet.All);
        }
        else
        {
            _position++;
            EmitRepeat(_wildcardBytes);
        }
    }

    private bool IsAtAnyDirectories() =>
        _pattern.AsSpan(_position).StartsWith("**")
        && _position + 2 < _pattern.Length
        && IsSeparatorBesideDoubleStar(_pattern[_position + 2])
        && (_position == _sectionStart || IsAfterSeparator());

    private bool IsAtEverythingBelow() =>
        _pattern.AsSpan(_position).StartsWith("**") && IsAfterSeparator() && IsSectionEnd(_position + 2);

    private bool IsAfterSeparator() => _position > 0 && IsSeparatorBesideDoubleStar(_pattern[_position - 1]);

    private bool IsSectionEnd(int position) =>
        position == _pattern.Length || (_openGroups.Count > 0 && ",}".Contains(_pattern[position]));

    /// <summary>
    /// Compiles the class whose <c>[</c> was just read. When nothing closes it and the options allow that, the
    /// <c>[</c> becomes a literal and what follows it is read again as ordinary glob syntax.
    /// </summary>
    private void CompileClass()
    {
        int membersStart = _position;
        bool isNegated = SkipNegation();

        // A ] straight after the opening is a member, not the end.
        ByteSet bytes = new();
        do
        {
            if (_position == _pattern.Length)
            {
                CompileUnclosedClass(membersStart);
                return;
            }

            CompileClassMember(bytes);
        }
        while (!IsAt(']'));

        _position++;
        FoldCase(bytes);
        EmitClass(isNegated ? bytes.Complement() : bytes);
    }

    /// <summary>Emits a class that matches <paramref name="bytes"/>, without <c>/</c> where the rules keep a class from matching it.</summary>
    private void EmitClass(ByteSet bytes)
    {
        if (_options is { Rules: GlobRules.Ripgrep16, LiteralSeparator: true })
        {
            bytes.Remove((byte)'/');
        }

        EmitConsume(bytes);
    }

    /// <summary>Reads past the <c>!</c> or <c>^</c> that negates a class, and returns whether there was one.</summary>
    private bool SkipNegation()
    {
        bool isNegated = IsAt('!') || IsAt('^');
        if (isNegated)
        {
            _position++;
        }

        return isNegated;
    }

    private void CompileUnclosedClass(int membersStart)
    {
        if (!_options.UnclosedClassIsLiteral)
        {
            throw SyntaxError(GlobSyntaxError.UnclosedClass);
        }

        _hasUnclosedClass = true;
        _position = membersStart;
        EmitConsume(ByteSet.Of((byte)'['));
    }

    /// <summary>
    /// Compiles one character or range of a class. A range may be continued, and each continuation moves its end, so
    /// <c>a-c-z</c> is <c>a-z</c> and <c>a-z-c</c> is <c>a-c</c>.
    /// </summary>
    private void CompileClassMember(ByteSet bytes)
    {
        Rune first = ReadRune();
        Rune last = first;
        while (IsAtRangeEnd())
        {
            _position++;
            last = ReadRune();
            if (first > last)
            {
                throw new GlobSyntaxException(_pattern, GlobSyntaxError.InvalidRange, (first, last));
            }
        }

        AddRuneRange(bytes, first, last);
    }

    /// <summary>Whether the position is at a <c>-</c> and the character that ends its range; a <c>-</c> before the closing <c>]</c> is a member.</summary>
    private bool IsAtRangeEnd() =>
        _position + 1 < _pattern.Length && _pattern[_position] == '-' && _pattern[_position + 1] != ']';

    /// <summary>
    /// Adds a class member byte by byte: a class matches one byte, so a character outside ASCII contributes each
    /// of its UTF-8 bytes, and a range spans from its first character's last byte to its last character's first.
    /// </summary>
    private static void AddRuneRange(ByteSet bytes, Rune first, Rune last)
    {
        Span<byte> firstBytes = stackalloc byte[4];
        Span<byte> lastBytes = stackalloc byte[4];
        firstBytes = firstBytes[..first.EncodeToUtf8(firstBytes)];
        lastBytes = lastBytes[..last.EncodeToUtf8(lastBytes)];
        foreach (byte value in firstBytes)
        {
            bytes.AddRange(value, value);
        }

        foreach (byte value in lastBytes)
        {
            bytes.AddRange(value, value);
        }

        if (first != last)
        {
            bytes.AddRange(firstBytes[^1], lastBytes[0]);
        }
    }

    private void OpenGroup()
    {
        if (_options.Rules == GlobRules.Ripgrep16 && _openGroups.Count == Ripgrep16MaximumOpenGroups)
        {
            throw SyntaxError(GlobSyntaxError.AlternatesNestedTooDeeply);
        }

        _openGroups.Push(new AlternateGroup());
        StartAlternate();
    }

    private void StartNextAlternate()
    {
        FinishAlternate(_openGroups.Peek());
        StartAlternate();
    }

    private void StartAlternate()
    {
        _position++;
        _sectionStart = _position;
        _openGroups.Peek().AlternateStart = _instructions.Count;
        Emit(new GlobInstruction(GlobOperation.Split));
    }

    /// <summary>Ends an alternate with a jump out of the group, and points its opening split at whatever follows; drops it when empty.</summary>
    private void FinishAlternate(AlternateGroup group)
    {
        bool isEmpty = _instructions.Count == group.AlternateStart + 1;
        if (isEmpty && !_options.EmptyAlternates)
        {
            _instructions.RemoveAt(group.AlternateStart);
            return;
        }

        group.Exits.Add(_instructions.Count);
        Emit(new GlobInstruction(GlobOperation.Jump));
        _instructions[group.AlternateStart] = new GlobInstruction(GlobOperation.Split, Target: _instructions.Count);
    }

    private void CloseGroup()
    {
        if (!_openGroups.TryPop(out AlternateGroup? group))
        {
            throw SyntaxError(GlobSyntaxError.UnopenedAlternates);
        }

        _position++;
        FinishAlternate(group);
        if (group.Exits.Count == 0)
        {
            return;
        }

        Emit(new GlobInstruction(GlobOperation.Fail));
        foreach (int exit in group.Exits)
        {
            _instructions[exit] = new GlobInstruction(GlobOperation.Jump, Target: _instructions.Count);
        }
    }

    /// <summary>Emits a loop that consumes any number of <paramref name="bytes"/>.</summary>
    private void EmitRepeat(ByteSet bytes)
    {
        int start = _instructions.Count;
        Emit(new GlobInstruction(GlobOperation.Split, Target: start + 3));
        EmitConsume(bytes);
        Emit(new GlobInstruction(GlobOperation.Jump, Target: start));
    }

    /// <summary>Emits an optional run of anything that ends in <c>/</c>.</summary>
    private void EmitAnyDirectories()
    {
        int start = _instructions.Count;
        Emit(new GlobInstruction(GlobOperation.Split, Target: start + 5));
        EmitRepeat(ByteSet.All);
        EmitConsume(ByteSet.Of((byte)'/'));
    }

    private void EmitConsume(ByteSet bytes) => Emit(new GlobInstruction(GlobOperation.Consume, bytes));

    private void Emit(GlobInstruction instruction) => _instructions.Add(instruction);

    private void FoldCase(ByteSet bytes)
    {
        if (_options.CaseInsensitive)
        {
            bytes.AddOtherAsciiCase();
        }
    }

    /// <summary>Reads the character at the position, or U+FFFD for half a surrogate pair, as encoding a path to UTF-8 does.</summary>
    private Rune ReadRune()
    {
        Rune.DecodeFromUtf16(_pattern.AsSpan(_position), out Rune rune, out int length);
        _position += length;
        return rune;
    }

    private GlobSyntaxException SyntaxError(GlobSyntaxError error) => new(_pattern, error);
}
