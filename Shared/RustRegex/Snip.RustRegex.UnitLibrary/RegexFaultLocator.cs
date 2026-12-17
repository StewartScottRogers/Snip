using System.Buffers;
using System.Text.RegularExpressions;

namespace Snip.RustRegex;

/// <summary>
/// Finds the Rust regex crate's reason and caret span for a pattern .NET refuses, from the
/// <see cref="RegexParseError"/> .NET raises and its offset mapped back into the pattern. fd and ripgrep
/// share it; each port keeps its own wording around the reason (ADR-0026, ADR-0029).
/// </summary>
public static class RegexFaultLocator
{
    private const string UnrecognizedEscape = "unrecognized escape sequence";
    private const string IncompleteEscape = "incomplete escape sequence, reached end of pattern prematurely";
    private const string UnrecognizedFlag = "unrecognized flag";
    private const string InvalidCaptureCharacter = "invalid capture group character";
    private const string Backreference = "backreferences are not supported";

    /// <summary>The characters a capture group name may hold after its first.</summary>
    private static readonly SearchValues<char> NameCharacters =
        SearchValues.Create("_.[]0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    /// <summary>Finds the fault from the pattern as given and .NET's offset into it, or <see langword="null"/> when the regex crate would accept the pattern.</summary>
    private delegate RegexFault? Locator(string pattern, int offset);

    /// <summary>
    /// The regex crate's reason and caret span for <paramref name="pattern"/>, or <see langword="null"/> when
    /// <paramref name="error"/> is not mapped or the regex crate would accept the pattern.
    /// </summary>
    /// <param name="pattern">The pattern as the regex crate sees it.</param>
    /// <param name="error">What .NET reported for the pattern's translation.</param>
    /// <param name="patternOffset">.NET's offset, mapped back into <paramref name="pattern"/>.</param>
    public static RegexFault? Locate(string pattern, RegexParseError error, int patternOffset)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return Faults.TryGetValue(error, out Locator? locate) ? locate(pattern, patternOffset) : null;
    }

    /// <summary>For each mapped .NET error kind: how to find the regex crate's reason and span.</summary>
    private static readonly Dictionary<RegexParseError, Locator> Faults = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = (pattern, _) => new RegexFault("unclosed group", LastUnclosedGroup(pattern), 1),
        [RegexParseError.InsufficientOpeningParentheses] = (_, offset) => new RegexFault("unopened group", offset - 1, 1),
        [RegexParseError.UnterminatedBracket] = (pattern, _) => new RegexFault("unclosed character class", pattern.LastIndexOf('['), 1),
        [RegexParseError.QuantifierAfterNothing] = (_, offset) => new RegexFault("repetition operator missing expression", offset - 1, 1),
        [RegexParseError.UnrecognizedEscape] = (_, offset) => new RegexFault(UnrecognizedEscape, offset - 2, 2),
        [RegexParseError.ReversedQuantifierRange] = RepetitionRange,
        [RegexParseError.ReversedCharacterRange] = (_, offset) => new RegexFault("invalid character class range, the start must be <= the end", offset - 3, 3),
        [RegexParseError.ShorthandClassInCharacterRange] = (pattern, offset) => new RegexFault("invalid range boundary, must be a literal", offset - 2, EscapeLength(pattern, offset - 2)),
        [RegexParseError.UnescapedEndingBackslash] = (_, offset) => new RegexFault(IncompleteEscape, offset - 1, 1),
        [RegexParseError.UnrecognizedUnicodeProperty] = UnicodeProperty,
        [RegexParseError.InvalidUnicodePropertyEscape] = (pattern, offset) => offset == pattern.Length ? new RegexFault(IncompleteEscape, offset, 1) : null,
        [RegexParseError.MissingControlCharacter] = EscapeBefore,
        [RegexParseError.UnrecognizedControlCharacter] = EscapeBefore,
        [RegexParseError.MalformedNamedReference] = EscapeBefore,
        [RegexParseError.UndefinedNamedReference] = NamedReference,
        [RegexParseError.UndefinedNumberedReference] = (pattern, offset) => new RegexFault(Backreference, pattern.LastIndexOf('\\', offset - 1), 2),
        [RegexParseError.InsufficientOrInvalidHexDigits] = HexDigits,
        [RegexParseError.CaptureGroupNameInvalid] = CaptureName,
        [RegexParseError.CaptureGroupOfZero] = CaptureName,
        [RegexParseError.UnterminatedComment] = (pattern, offset) => new RegexFault(UnrecognizedFlag, pattern.LastIndexOf("(?#", offset - 1, StringComparison.Ordinal) + 2, 1),
        [RegexParseError.InvalidGroupingConstruct] = GroupingConstruct,
        [RegexParseError.QuantifierOrCaptureGroupOutOfRange] = DecimalLiteral,
        [RegexParseError.AlternationHasTooManyConditions] = Conditional,
        [RegexParseError.AlternationHasMalformedCondition] = Conditional,
        [RegexParseError.AlternationHasMalformedReference] = Conditional,
        [RegexParseError.AlternationHasNamedCapture] = Conditional,
        [RegexParseError.AlternationHasComment] = Conditional,
        [RegexParseError.AlternationHasUndefinedReference] = Conditional,
    };

    private static RegexFault? RepetitionRange(string pattern, int offset)
    {
        int start = pattern.LastIndexOf('{', offset - 1);
        return new RegexFault("invalid repetition count range, the start must be <= the end", start, offset - start);
    }

    /// <summary>The length of the escape at <paramref name="start"/>: a whole <c>\p{...}</c>, else two characters.</summary>
    private static int EscapeLength(string pattern, int start) =>
        pattern.AsSpan(start + 2).StartsWith('{') ? pattern.IndexOf('}', start) - start + 1 : 2;

    private static RegexFault? UnicodeProperty(string pattern, int offset)
    {
        int start = pattern.LastIndexOf('\\', offset - 1);
        return new RegexFault("Unicode property not found", start, offset - start);
    }

    private static RegexFault? EscapeBefore(string pattern, int offset) => new RegexFault(UnrecognizedEscape, pattern.LastIndexOf('\\', offset - 1), 2);

    /// <summary>A <c>\k</c> escape the regex crate does not know, or the <c>-</c> of a .NET balancing group name.</summary>
    private static RegexFault? NamedReference(string pattern, int offset)
    {
        int escape = pattern.LastIndexOf('\\', offset - 1);
        return escape >= 0 && pattern[escape + 1] == 'k'
            ? new RegexFault(UnrecognizedEscape, escape, 2)
            : new RegexFault(InvalidCaptureCharacter, pattern.LastIndexOf('-', offset - 1), 1);
    }

    /// <summary>A <c>\x</c> or <c>\u</c> escape cut short by the end of the pattern or by a character that is not a hexadecimal digit.</summary>
    private static RegexFault? HexDigits(string pattern, int offset)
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

        return index == pattern.Length ? new RegexFault(IncompleteEscape, index, 1) : new RegexFault("invalid hexadecimal digit", index, 1);
    }

    /// <summary>
    /// A capture group name .NET refuses. The regex crate marks the name's first character that a name
    /// cannot hold: <c>_</c> and ASCII letters anywhere, digits, <c>.</c>, <c>[</c> and <c>]</c> after the first.
    /// The name is found from its group's <c>(?</c>, as .NET's offset can fall before the <c>&lt;</c>.
    /// </summary>
    private static RegexFault? CaptureName(string pattern, int offset)
    {
        int name = pattern.IndexOf('<', pattern.LastIndexOf("(?", offset - 1, StringComparison.Ordinal)) + 1;
        if (pattern[name] == '>')
        {
            return new RegexFault("empty capture group name", name, 1);
        }

        int invalid = char.IsAsciiDigit(pattern[name]) ? 0 : pattern.AsSpan(name).IndexOfAnyExcept(NameCharacters);
        return invalid < 0
            ? new RegexFault("unclosed capture group name", pattern.Length, 1)
            : new RegexFault(InvalidCaptureCharacter, name + invalid, 1);
    }

    /// <summary>A <c>(?</c> group .NET cannot read: cut short, an unclosed name, or a flag the regex crate does not know.</summary>
    private static RegexFault? GroupingConstruct(string pattern, int offset)
    {
        int group = pattern.LastIndexOf("(?", offset - 1, StringComparison.Ordinal);
        int index = group + 2;
        if (index == pattern.Length)
        {
            return new RegexFault("unclosed group", group, 1);
        }

        return pattern[index] == '<' || string.CompareOrdinal(pattern, index, "P<", 0, 2) == 0
            ? new RegexFault("unclosed capture group name", pattern.Length, 1)
            : Flags(pattern, index);
    }

    private static RegexFault? Flags(string pattern, int index)
    {
        int end = pattern.AsSpan(index).IndexOfAnyExcept("imsxuUR-");
        return end < 0 ? new RegexFault("expected flag but got end of regex", pattern.Length, 1) : FlagGroupEnd(pattern, index + end);
    }

    /// <summary>The character after a group's flags: a flag group the regex crate accepts but .NET does not, such as <c>(?U)</c>, or a flag it does not know.</summary>
    private static RegexFault? FlagGroupEnd(string pattern, int index) =>
        pattern[index] is ':' or ')' ? null : new RegexFault(UnrecognizedFlag, index, 1);

    private static RegexFault? DecimalLiteral(string pattern, int offset)
    {
        int start = pattern.LastIndexOfAny(['{', ','], offset - 1) + 1;

        // The '}' appended ends the digits even when they run to the end of the pattern.
        int length = (pattern + "}").AsSpan(start).IndexOfAnyExceptInRange('0', '9');
        return new RegexFault("decimal literal invalid", start, length);
    }

    /// <summary>
    /// A .NET conditional error: the regex crate refuses a conditional's <c>(?(</c> as an unrecognized
    /// flag at its second <c>(</c>. The translator refuses the first one before .NET sees it, so the first
    /// <c>(?(</c> in the pattern is the one meant.
    /// </summary>
    private static RegexFault? Conditional(string pattern, int _) =>
        new RegexFault(UnrecognizedFlag, pattern.IndexOf("(?(", StringComparison.Ordinal) + 2, 1);

    /// <summary>The index of the innermost <c>(</c> still open at the end of <paramref name="pattern"/>, skipping escapes and character classes.</summary>
    /// <returns>The index of that <c>(</c>, or 0 when no group is open.</returns>
    /// <param name="pattern">The pattern to scan.</param>
    public static int LastUnclosedGroup(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        Stack<int> open = new();
        int index = 0;
        while (index < pattern.Length)
        {
            index = Step(pattern, index, open);
        }

        return open.Count > 0 ? open.Peek() : 0;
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
}
