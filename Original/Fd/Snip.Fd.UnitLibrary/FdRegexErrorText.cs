using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Fd;

/// <summary>
/// Writes fd 10.5.2's own text for a regular expression its regex crate refuses: the pattern, a caret
/// under the part at fault, the reason and fd's note on literal and glob searches. Built from the
/// <see cref="RegexParseException"/> .NET raises for the same pattern, or from the pattern itself when
/// .NET's NonBacktracking engine refuses a construct the regex crate also refuses (ADR-0026, ADR-0028).
/// </summary>
internal static class FdRegexErrorText
{
    /// <summary>fd's note after every regex parse error.</summary>
    internal const string Note = "Note: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.";

    private const string UnrecognizedEscape = "unrecognized escape sequence";
    private const string IncompleteEscape = "incomplete escape sequence, reached end of pattern prematurely";
    private const string UnrecognizedFlag = "unrecognized flag";
    private const string InvalidCaptureCharacter = "invalid capture group character";
    private const string Backreference = "backreferences are not supported";
    private const string LookAround = "look-around, including look-ahead and look-behind, is not supported";
    private const string PythonNamedGroup = "(?P<";

    /// <summary>The regex crate's reason for a pattern and the span its caret marks.</summary>
    private readonly record struct Fault(string Reason, int Start, int Length);

    /// <summary>Finds the fault from the pattern as given and .NET's offset into it, or <see langword="null"/> when the regex crate would accept the pattern.</summary>
    private delegate Fault? Locator(string pattern, int offset);

    /// <summary>
    /// fd's whole error text for <paramref name="pattern"/>, ending in a newline, or <see langword="null"/>
    /// when the error is one whose text is not mapped to fd's.
    /// </summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    /// <param name="exception">What .NET reported for it.</param>
    public static string? Describe(string pattern, RegexParseException exception)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(exception);
        return Faults.TryGetValue(exception.Error, out Locator? locate)
            ? Format(pattern, locate(pattern, PatternOffset(pattern, exception.Offset)))
            : null;
    }

    /// <summary>
    /// fd's whole error text for a <paramref name="pattern"/> .NET's NonBacktracking engine refused with a
    /// <see cref="NotSupportedException"/>: the first look-around, backreference, <c>\c</c> escape or
    /// conditional in it, or <see langword="null"/> when it holds none of them.
    /// </summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    public static string? DescribeUnsupported(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return Format(pattern, FirstUnsupported(pattern));
    }

    /// <summary>For each mapped .NET error kind: how to find the regex crate's reason and span.</summary>
    private static readonly Dictionary<RegexParseError, Locator> Faults = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = (pattern, _) => new Fault("unclosed group", LastUnclosedGroup(pattern), 1),
        [RegexParseError.InsufficientOpeningParentheses] = (_, offset) => new Fault("unopened group", offset - 1, 1),
        [RegexParseError.UnterminatedBracket] = (pattern, _) => new Fault("unclosed character class", pattern.LastIndexOf('['), 1),
        [RegexParseError.QuantifierAfterNothing] = (_, offset) => new Fault("repetition operator missing expression", offset - 1, 1),
        [RegexParseError.UnrecognizedEscape] = (_, offset) => new Fault(UnrecognizedEscape, offset - 2, 2),
        [RegexParseError.ReversedQuantifierRange] = RepetitionRange,
        [RegexParseError.ReversedCharacterRange] = (_, offset) => new Fault("invalid character class range, the start must be <= the end", offset - 3, 3),
        [RegexParseError.ShorthandClassInCharacterRange] = (pattern, offset) => new Fault("invalid range boundary, must be a literal", offset - 2, EscapeLength(pattern, offset - 2)),
        [RegexParseError.UnescapedEndingBackslash] = (_, offset) => new Fault(IncompleteEscape, offset - 1, 1),
        [RegexParseError.UnrecognizedUnicodeProperty] = UnicodeProperty,
        [RegexParseError.InvalidUnicodePropertyEscape] = (pattern, offset) => offset == pattern.Length ? new Fault(IncompleteEscape, offset, 1) : null,
        [RegexParseError.MissingControlCharacter] = EscapeBefore,
        [RegexParseError.UnrecognizedControlCharacter] = EscapeBefore,
        [RegexParseError.MalformedNamedReference] = EscapeBefore,
        [RegexParseError.UndefinedNamedReference] = NamedReference,
        [RegexParseError.UndefinedNumberedReference] = (pattern, offset) => new Fault(Backreference, pattern.LastIndexOf('\\', offset - 1), 2),
        [RegexParseError.InsufficientOrInvalidHexDigits] = HexDigits,
        [RegexParseError.CaptureGroupNameInvalid] = CaptureName,
        [RegexParseError.CaptureGroupOfZero] = CaptureName,
        [RegexParseError.UnterminatedComment] = (pattern, offset) => new Fault(UnrecognizedFlag, pattern.LastIndexOf("(?#", offset - 1, StringComparison.Ordinal) + 2, 1),
        [RegexParseError.InvalidGroupingConstruct] = GroupingConstruct,
        [RegexParseError.QuantifierOrCaptureGroupOutOfRange] = DecimalLiteral,
        [RegexParseError.AlternationHasTooManyConditions] = Conditional,
        [RegexParseError.AlternationHasMalformedCondition] = Conditional,
        [RegexParseError.AlternationHasMalformedReference] = Conditional,
        [RegexParseError.AlternationHasNamedCapture] = Conditional,
        [RegexParseError.AlternationHasComment] = Conditional,
        [RegexParseError.AlternationHasUndefinedReference] = Conditional,
    };

    /// <summary>
    /// Turns an offset into the expression .NET parsed, where every <c>(?P&lt;</c> was rewritten to
    /// <c>(?&lt;</c>, into an offset into the pattern as given.
    /// </summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    /// <param name="offset">.NET's offset into the rewritten expression.</param>
    internal static int PatternOffset(string pattern, int offset)
    {
        int shift = 0;
        int found = pattern.IndexOf(PythonNamedGroup, StringComparison.Ordinal);
        while (found >= 0 && found - shift < offset)
        {
            shift++;
            found = pattern.IndexOf(PythonNamedGroup, found + PythonNamedGroup.Length, StringComparison.Ordinal);
        }

        return offset + shift;
    }

    private static Fault? RepetitionRange(string pattern, int offset)
    {
        int start = pattern.LastIndexOf('{', offset - 1);
        return new Fault("invalid repetition count range, the start must be <= the end", start, offset - start);
    }

    /// <summary>The length of the escape at <paramref name="start"/>: a whole <c>\p{...}</c>, else two characters.</summary>
    private static int EscapeLength(string pattern, int start) =>
        pattern.AsSpan(start + 2).StartsWith('{') ? pattern.IndexOf('}', start) - start + 1 : 2;

    private static Fault? UnicodeProperty(string pattern, int offset)
    {
        int start = pattern.LastIndexOf('\\', offset - 1);
        return new Fault("Unicode property not found", start, offset - start);
    }

    private static Fault? EscapeBefore(string pattern, int offset) => new Fault(UnrecognizedEscape, pattern.LastIndexOf('\\', offset - 1), 2);

    /// <summary>A <c>\k</c> escape the regex crate does not know, or the <c>-</c> of a .NET balancing group name.</summary>
    private static Fault? NamedReference(string pattern, int offset)
    {
        int escape = pattern.LastIndexOf('\\', offset - 1);
        return escape >= 0 && pattern[escape + 1] == 'k'
            ? new Fault(UnrecognizedEscape, escape, 2)
            : new Fault(InvalidCaptureCharacter, pattern.LastIndexOf('-', offset - 1), 1);
    }

    /// <summary>A <c>\x</c> or <c>\u</c> escape cut short by the end of the pattern or by a character that is not a hexadecimal digit.</summary>
    private static Fault? HexDigits(string pattern, int offset)
    {
        int escape = pattern.LastIndexOf('\\', offset - 1);
        int index = escape + 2;
        if (pattern.AsSpan(index).StartsWith('{'))
        {
            // The regex crate accepts \x{...}; .NET does not.
            return null;
        }

        int end = Math.Min(index + (pattern[escape + 1] == 'u' ? 4 : 2), pattern.Length);
        while (index < end && char.IsAsciiHexDigit(pattern[index]))
        {
            index++;
        }

        return index == pattern.Length ? new Fault(IncompleteEscape, index, 1) : new Fault("invalid hexadecimal digit", index, 1);
    }

    private static Fault? CaptureName(string pattern, int offset)
    {
        int name = pattern.LastIndexOf('<', offset - 1) + 1;
        return new Fault(pattern[name] == '>' ? "empty capture group name" : InvalidCaptureCharacter, name, 1);
    }

    /// <summary>A <c>(?</c> group .NET cannot read: cut short, an unclosed name, or a flag the regex crate does not know.</summary>
    private static Fault? GroupingConstruct(string pattern, int offset)
    {
        int group = pattern.LastIndexOf("(?", offset - 1, StringComparison.Ordinal);
        int index = group + 2;
        if (index == pattern.Length)
        {
            return new Fault("unclosed group", group, 1);
        }

        return pattern[index] == '<' || string.CompareOrdinal(pattern, index, "P<", 0, 2) == 0
            ? new Fault("unclosed capture group name", pattern.Length, 1)
            : Flags(pattern, index);
    }

    private static Fault? Flags(string pattern, int index)
    {
        int end = pattern.AsSpan(index).IndexOfAnyExcept("imsxuUR-");
        return end < 0 ? new Fault("expected flag but got end of regex", pattern.Length, 1) : FlagGroupEnd(pattern, index + end);
    }

    /// <summary>The character after a group's flags: a flag group the regex crate accepts but .NET does not, such as <c>(?U)</c>, or a flag it does not know.</summary>
    private static Fault? FlagGroupEnd(string pattern, int index) =>
        pattern[index] is ':' or ')' ? null : new Fault(UnrecognizedFlag, index, 1);

    private static Fault? DecimalLiteral(string pattern, int offset)
    {
        int start = pattern.LastIndexOfAny(['{', ','], offset - 1) + 1;

        // The '}' appended ends the digits even when they run to the end of the pattern.
        int length = (pattern + "}").AsSpan(start).IndexOfAnyExceptInRange('0', '9');
        return new Fault("decimal literal invalid", start, length);
    }

    /// <summary>A .NET conditional error: the regex crate stops at the first construct it refuses, a conditional's <c>(</c> among them.</summary>
    private static Fault? Conditional(string pattern, int _) => FirstUnsupported(pattern);

    /// <summary>The first construct the regex crate refuses that .NET's NonBacktracking engine also refuses, skipping character classes.</summary>
    private static Fault? FirstUnsupported(string pattern)
    {
        Stack<int> groups = new();
        int index = 0;
        while (index < pattern.Length)
        {
            Fault? fault = pattern[index] == '\\' ? UnsupportedEscape(pattern, index) : UnsupportedGroup(pattern, index);
            if (fault is not null)
            {
                return fault;
            }

            index = Step(pattern, index, groups);
        }

        return null;
    }

    private static Fault? UnsupportedEscape(string pattern, int index)
    {
        char next = index + 1 < pattern.Length ? pattern[index + 1] : '\0';
        if (next == 'c')
        {
            return new Fault(UnrecognizedEscape, index, 2);
        }

        return next is >= '1' and <= '9' ? new Fault(Backreference, index, 2) : null;
    }

    private static Fault? UnsupportedGroup(string pattern, int index)
    {
        if (StartsAt(pattern, index, "(?=") || StartsAt(pattern, index, "(?!"))
        {
            return new Fault(LookAround, index, 3);
        }

        if (StartsAt(pattern, index, "(?<=") || StartsAt(pattern, index, "(?<!"))
        {
            return new Fault(LookAround, index, 4);
        }

        return StartsAt(pattern, index, "(?(") ? new Fault(UnrecognizedFlag, index + 2, 1) : null;
    }

    private static bool StartsAt(string pattern, int index, string value) =>
        string.CompareOrdinal(pattern, index, value, 0, value.Length) == 0;

    /// <summary>The index of the innermost <c>(</c> still open at the end of <paramref name="pattern"/>, skipping escapes and character classes.</summary>
    /// <param name="pattern">A pattern with at least one unclosed group.</param>
    internal static int LastUnclosedGroup(string pattern)
    {
        Stack<int> open = new();
        int index = 0;
        while (index < pattern.Length)
        {
            index = Step(pattern, index, open);
        }

        return open.Peek();
    }

    private static int Step(string pattern, int index, Stack<int> open)
    {
        char current = pattern[index];
        if (current == '\\')
        {
            return index + 2;
        }

        if (current == '[')
        {
            return SkipClass(pattern, index);
        }

        TrackGroup(current, index, open);
        return index + 1;
    }

    private static void TrackGroup(char current, int index, Stack<int> open)
    {
        if (current == '(')
        {
            open.Push(index);
        }
        else if (current == ')' && open.Count > 0)
        {
            open.Pop();
        }
    }

    private static int SkipClass(string pattern, int index)
    {
        // A ']' straight after '[' or '[^' is a literal member, not the end of the class.
        int scan = index + 1;
        scan += scan < pattern.Length && pattern[scan] == '^' ? 1 : 0;
        scan += scan < pattern.Length && pattern[scan] == ']' ? 1 : 0;
        int end = pattern.IndexOf(']', Math.Min(scan, pattern.Length));
        return end < 0 ? pattern.Length : end + 1;
    }

    private static string? Format(string pattern, Fault? fault)
    {
        if (fault is not { } found)
        {
            return null;
        }

        StringBuilder text = new();
        text.Append("[fd error]: regex parse error:\n    ").Append(pattern).Append("\n    ")
            .Append(' ', found.Start).Append('^', found.Length)
            .Append("\nerror: ").Append(found.Reason).Append("\n\n").Append(Note).Append('\n');
        return text.ToString();
    }
}
