using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// Checks a pattern against the syntax of Go's <c>regexp</c> package, reading it left to right as Go's parser does, so
/// the first error found and the part of the pattern quoted are Go's. It only checks: .NET still compiles the pattern.
/// </summary>
internal sealed class GoRegexSyntax
{
    private const string InvalidRange = "invalid character class range";
    private const string InvalidCount = "invalid repeat count";

    // One code point; a lone surrogate counts as one.
    private const string CodePoint = @"(?:[\uD800-\uDBFF][\uDC00-\uDFFF]|[\s\S])";

    // The hexadecimal digits of a code point up to 10FFFF.
    private const string BracedDigits = "0*(?:10[0-9A-Fa-f]{4}|[0-9A-Fa-f]{1,5})";

    private static readonly Regex CodePointAt = new(@"\G" + CodePoint, RegexOptions.CultureInvariant);

    private static readonly Regex Repetition = new(@"\G(?:[*+?]|(?<count>\{(?<minimum>0|[1-9][0-9]*)(?:(?<comma>,)(?<maximum>0|[1-9][0-9]*)?)?\}))\??", RegexOptions.CultureInvariant);

    // An unclosed name quotes the rest of the pattern; (?P< and (?< at the very end are flags to Go.
    private static readonly Regex NamedGroupStart = new(@"\G\(\?P?<(?!\z)(?:(?<valid>[0-9A-Za-z_]+>)|[^>]*>?)", RegexOptions.CultureInvariant);

    // Go quotes flags it refuses up to and including the first character it does not expect.
    private static readonly Regex Flags = new(@"\G\(\?(?:[imsU]*(?:-[imsU]+)?[:)]|(?<refused>[imsU]*(?:-[imsU]*)?" + CodePoint + "?))", RegexOptions.CultureInvariant);

    private static readonly Regex QuotedLiterals = new(@"\G\\Q(?<literal>[\s\S]*?)(?:\\E|\z)", RegexOptions.CultureInvariant);

    private static readonly Regex Assertion = new(@"\G\\[AbBz]", RegexOptions.CultureInvariant);

    private static readonly Regex PerlClass = new(@"\G\\[dDsSwW]", RegexOptions.CultureInvariant);

    private static readonly Regex UnicodeClass = new(@"\G\\[pP](?:(?<open>\{)(?<name>[^}]*)(?<close>\})?|(?<name>" + CodePoint + ")?)", RegexOptions.CultureInvariant);

    private static readonly Regex BracketedClassStart = new(@"\G\[\^?", RegexOptions.CultureInvariant);

    private static readonly Regex PosixClass = new(@"\G\[:(?<name>[\s\S]*?):\]", RegexOptions.CultureInvariant);

    private static readonly Regex RangeHyphen = new(@"\G-(?=[^\]])", RegexOptions.CultureInvariant);

    private static readonly Regex Character = new(
        @"\G(?:(?!\\)(?<literal>" + CodePoint + @")|\\(?:(?<literal>[\x00-\x7F-[0-9A-Za-z]])|(?<octal>0[0-7]{0,2}|[1-7][0-7]{1,2})"
        + @"|x(?<hexadecimal>[0-9A-Fa-f]{2})|x\{(?<hexadecimal>" + BracedDigits + @")\}|(?<control>[afnrtv])))",
        RegexOptions.CultureInvariant);

    // Go quotes an escape it refuses up to and including the character that made it give up.
    private static readonly Regex RefusedEscape = new(@"\G\\(?:x\{(?:" + BracedDigits + ")?" + CodePoint + "?|x" + CodePoint + "{0,2}|" + CodePoint + ")", RegexOptions.CultureInvariant);

    private readonly string pattern;
    private readonly Stack<OpenGroup> groups = new([new OpenGroup(captures: false)]);
    private int position;

    // Where the repetition just read starts, or -1 when the last thing read was not one.
    private int repetitionStart = -1;

    private GoRegexSyntax(string pattern) => this.pattern = pattern;

    /// <summary>Checks a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <exception cref="MillerFormatException">Go refuses the pattern; the message is mlr's.</exception>
    public static void Check(string pattern) => new GoRegexSyntax(pattern).Check();

    private static MillerFormatException Error(string kind, string quoted) => new($"mlr: error parsing regexp: {kind}: `{quoted}`");

    private void Check()
    {
        while (this.position < this.pattern.Length)
        {
            int start = this.position;
            this.repetitionStart = TryReadRepetition() ? start : ReadOther();
        }

        if (this.groups.Count > 1)
        {
            throw Error("missing closing )", this.pattern);
        }

        RequireWithinLimits(this.groups.Pop().Close());
    }

    /// <summary>Reads anything but a repetition.</summary>
    /// <returns>-1, for <see cref="repetitionStart"/>.</returns>
    private int ReadOther()
    {
        switch (this.pattern[this.position])
        {
            case '(':
                ReadGroupStart();
                break;
            case ')':
                ReadGroupEnd();
                break;
            case '|':
                this.groups.Peek().StartAlternative();
                this.position++;
                break;
            default:
                ReadAtom();
                break;
        }

        return -1;
    }

    private void ReadAtom()
    {
        switch (this.pattern[this.position])
        {
            case '[':
                ReadBracketedClass();
                break;
            case '\\':
                ReadEscape();
                break;
            default:
                this.position += CodePointAt.Match(this.pattern, this.position).Length;
                Add(GoRegexPiece.Single);
                break;
        }
    }

    private void Add(GoRegexPiece piece) => this.groups.Peek().Sequence.Add(piece);

    private void RequireWithinLimits(GoRegexPiece piece)
    {
        if (!piece.IsWithinSizeLimit)
        {
            throw Error("expression too large", this.pattern);
        }

        if (!piece.IsWithinHeightLimit)
        {
            throw Error("expression nests too deeply", this.pattern);
        }
    }

    private bool TryReadRepetition()
    {
        Match repetition = Repetition.Match(this.pattern, this.position);
        if (!repetition.Success)
        {
            return false;
        }

        (int minimum, int? maximum) = CountsOf(repetition);
        RequireRepeatable(repetition);
        List<GoRegexPiece> sequence = this.groups.Peek().Sequence;
        bool counted = repetition.Groups["count"].Success;
        GoRegexPiece repeated = counted ? sequence[^1].Repeat(minimum, maximum) : sequence[^1].Repeat(repetition.Value[0]);
        if (!repeated.IsWithinCopyLimit)
        {
            throw Error(InvalidCount, repetition.Value);
        }

        RequireWithinLimits(repeated);
        sequence[^1] = repeated;
        this.position += repetition.Length;
        return true;
    }

    private static (int Minimum, int? Maximum) CountsOf(Match repetition)
    {
        Group count = repetition.Groups["count"];
        if (!count.Success)
        {
            return (0, null);
        }

        int minimum = Number(repetition.Groups["minimum"])!.Value;
        int? maximum = repetition.Groups["comma"].Success ? Number(repetition.Groups["maximum"]) : minimum;
        return Math.Max(minimum, maximum ?? 0) <= 1000 && minimum <= (maximum ?? minimum)
            ? (minimum, maximum)
            : throw Error(InvalidCount, count.Value);
    }

    private static int? Number(Group digits) =>
        !digits.Success ? null
        : int.TryParse(digits.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number
        : int.MaxValue;

    private void RequireRepeatable(Match repetition)
    {
        if (this.repetitionStart >= 0)
        {
            throw Error("invalid nested repetition operator", this.pattern[this.repetitionStart..(repetition.Index + repetition.Length)]);
        }

        if (this.groups.Peek().Sequence.Count == 0)
        {
            throw Error("missing argument to repetition operator", repetition.Value);
        }
    }

    private void ReadGroupStart()
    {
        Match named = NamedGroupStart.Match(this.pattern, this.position);
        if (named.Success)
        {
            RequireValidName(named);
            OpenGroupOf(named.Length, captures: true);
            return;
        }

        Match flags = Flags.Match(this.pattern, this.position);
        if (!flags.Success)
        {
            OpenGroupOf(1, captures: true);
        }
        else if (flags.Groups["refused"].Success)
        {
            throw Error("invalid or unsupported Perl syntax", flags.Value);
        }
        else if (flags.Value.EndsWith(':'))
        {
            OpenGroupOf(flags.Length, captures: false);
        }
        else
        {
            this.position += flags.Length;
        }
    }

    private static void RequireValidName(Match named)
    {
        if (!named.Groups["valid"].Success)
        {
            throw Error("invalid named capture", named.Value);
        }
    }

    private void OpenGroupOf(int length, bool captures)
    {
        this.groups.Push(new OpenGroup(captures));
        this.position += length;
    }

    private void ReadGroupEnd()
    {
        if (this.groups.Count == 1)
        {
            throw Error("unexpected )", this.pattern);
        }

        GoRegexPiece group = this.groups.Pop().Close();
        RequireWithinLimits(group);
        Add(group);
        this.position++;
    }

    private void ReadEscape()
    {
        Match quoted = QuotedLiterals.Match(this.pattern, this.position);
        if (quoted.Success)
        {
            this.position += quoted.Length;
            this.groups.Peek().Sequence.AddRange(quoted.Groups["literal"].Value.EnumerateRunes().Select(_ => GoRegexPiece.Single));
            return;
        }

        if (!TryReadNamedClass() && !TryRead(Assertion))
        {
            ReadCharacter(this.position);
        }

        Add(GoRegexPiece.Single);
    }

    private bool TryRead(Regex token)
    {
        Match match = token.Match(this.pattern, this.position);
        this.position += match.Length;
        return match.Success;
    }

    /// <summary>Reads <c>\d</c> and the like, or <c>\p{name}</c>.</summary>
    private bool TryReadNamedClass()
    {
        Match unicode = UnicodeClass.Match(this.pattern, this.position);
        if (!unicode.Success)
        {
            return TryRead(PerlClass);
        }

        bool unclosed = unicode.Groups["open"].Success && !unicode.Groups["close"].Success;
        if (unclosed || !GoRegexClassNames.IsUnicode(unicode.Groups["name"].Value))
        {
            throw Error(InvalidRange, unicode.Value);
        }

        this.position += unicode.Length;
        return true;
    }

    private void ReadBracketedClass()
    {
        int start = this.position;
        this.position += BracketedClassStart.Match(this.pattern, this.position).Length;
        do
        {
            if (!TryReadPosixClass() && !TryReadNamedClass())
            {
                ReadRange(start);
            }
        }
        while (this.position == this.pattern.Length || this.pattern[this.position] != ']');

        this.position++;
        Add(GoRegexPiece.Single);
    }

    private bool TryReadPosixClass()
    {
        Match posix = PosixClass.Match(this.pattern, this.position);
        if (posix.Success && !GoRegexClassNames.IsPosix(posix.Groups["name"].Value))
        {
            throw Error(InvalidRange, posix.Value);
        }

        this.position += posix.Length;
        return posix.Success;
    }

    private void ReadRange(int classStart)
    {
        int start = this.position;
        int low = ReadCharacter(classStart);
        if (TryRead(RangeHyphen) && ReadCharacter(classStart) < low)
        {
            throw Error(InvalidRange, this.pattern[start..this.position]);
        }
    }

    /// <summary>Reads one character, escaped or not.</summary>
    /// <param name="classStart">Where the class around it starts, which Go quotes when the pattern ends too soon.</param>
    /// <returns>The code point.</returns>
    private int ReadCharacter(int classStart)
    {
        if (this.position == this.pattern.Length)
        {
            throw Error("missing closing ]", this.pattern[classStart..]);
        }

        if (this.position == this.pattern.Length - 1 && this.pattern[this.position] == '\\')
        {
            throw Error("trailing backslash at end of expression", string.Empty);
        }

        Match character = Character.Match(this.pattern, this.position);
        if (!character.Success)
        {
            throw Error("invalid escape sequence", RefusedEscape.Match(this.pattern, this.position).Value);
        }

        this.position += character.Length;
        return ValueOf(character);
    }

    private static int ValueOf(Match character)
    {
        if (character.Groups["octal"].Success)
        {
            return Convert.ToInt32(character.Groups["octal"].Value, 8);
        }

        if (character.Groups["hexadecimal"].Success)
        {
            return Convert.ToInt32(character.Groups["hexadecimal"].Value, 16);
        }

        return character.Groups["control"].Success
            ? "\a\f\n\r\t\v"["afnrtv".IndexOf(character.Groups["control"].Value, StringComparison.Ordinal)]
            : character.Groups["literal"].Value.EnumerateRunes().First().Value;
    }

    /// <summary>A group not closed yet.</summary>
    private sealed class OpenGroup(bool captures)
    {
        private readonly List<GoRegexPiece> alternatives = [];

        /// <summary>Gets the pieces of the alternative being read.</summary>
        public List<GoRegexPiece> Sequence { get; } = [];

        public void StartAlternative()
        {
            this.alternatives.Add(GoRegexPiece.Sequence(Sequence));
            Sequence.Clear();
        }

        public GoRegexPiece Close()
        {
            StartAlternative();
            GoRegexPiece alternation = GoRegexPiece.Alternation(this.alternatives);
            return captures ? alternation.Capture() : alternation;
        }
    }
}
