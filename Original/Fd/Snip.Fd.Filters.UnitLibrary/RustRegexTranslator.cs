using System.Globalization;

namespace Snip.Fd.Filters;

/// <summary>
/// Translates a pattern in the syntax of fd's regex crate to a .NET regular expression that matches
/// the same names, raising the regex crate's own error for what it refuses and .NET would accept
/// (ADR-0031). What both refuse is left for .NET to report, its offset mapped back by the result.
/// </summary>
internal sealed class RustRegexTranslator
{
    private const string UnrecognizedFlag = "unrecognized flag";
    private const string LookAround = "look-around, including look-ahead and look-behind, is not supported";
    private const string UnclosedCount = "unclosed counted repetition";

    private static readonly HashSet<string> WordBoundaries = new(["start", "end", "start-half", "end-half"], StringComparer.Ordinal);

    private readonly string pattern;
    private readonly TranslationBuffer output = new();
    private readonly Stack<int> groups = new();
    private readonly Dictionary<string, int> names = new(StringComparer.Ordinal);
    private int index;
    private int atomStart = -1;
    private bool repeated;

    private RustRegexTranslator(string pattern) => this.pattern = pattern;

    /// <summary>Translates <paramref name="pattern"/>.</summary>
    /// <returns>The .NET expression, with where each of its characters came from.</returns>
    /// <exception cref="RegexSyntaxException">The regex crate refuses the pattern.</exception>
    /// <exception cref="NotSupportedException">The pattern uses a class construct not yet translated.</exception>
    public static TranslationBuffer Translate(string pattern)
    {
        RustRegexTranslator translator = new(pattern);
        while (translator.index < pattern.Length)
        {
            translator.TranslateNext();
        }

        return translator.output;
    }

    private void TranslateNext()
    {
        switch (pattern[index])
        {
            case '(':
                OpenGroup();
                break;
            case ')':
                CloseGroup();
                break;
            case '|':
                output.AppendSource(pattern, index++, 1);
                EndAtom(-1);
                break;
            case '*' or '+' or '?' or '{':
                Repeat();
                break;
            default:
                TranslateAtom();
                break;
        }
    }

    private void EndAtom(int start)
    {
        atomStart = start;
        repeated = false;
    }

    private void TranslateAtom()
    {
        int start = output.Length;
        switch (pattern[index])
        {
            case '\\':
                TranslateEscape();
                break;
            case '[':
                index = RustClassTranslator.Translate(pattern, index, output);
                break;
            default:
                output.AppendSource(pattern, index++, 1);
                break;
        }

        EndAtom(start);
    }

    /// <summary>A repetition operator; .NET refuses one straight after another, so the first is grouped.</summary>
    private void Repeat()
    {
        if (atomStart < 0)
        {
            throw RegexSyntaxException.At("repetition operator missing expression", index, 1);
        }

        if (repeated)
        {
            output.Insert(atomStart, "(?:");
            output.Append(")", index - 1);
        }

        if (pattern[index] == '{')
        {
            TranslateCount();
        }
        else
        {
            output.AppendSource(pattern, index++, 1);
        }

        if (index < pattern.Length && pattern[index] == '?')
        {
            output.AppendSource(pattern, index++, 1);
        }

        repeated = true;
    }

    /// <summary>A counted repetition such as <c>{2,3}</c>, where the regex crate allows spaces and .NET does not.</summary>
    private void TranslateCount()
    {
        int open = index++;
        uint minimum = ReadCount(open);
        string text = "{" + minimum.ToString(CultureInfo.InvariantCulture);
        uint maximum = minimum;
        if (pattern[index] == ',')
        {
            index++;
            SkipSpaces(open);
            text += ",";
            maximum = pattern[index] == '}' ? uint.MaxValue : ReadCount(open);
            text += maximum == uint.MaxValue ? string.Empty : maximum.ToString(CultureInfo.InvariantCulture);
        }

        if (pattern[index] != '}')
        {
            throw RegexSyntaxException.At(UnclosedCount, open, index - open);
        }

        index++;
        if (maximum < minimum)
        {
            throw RegexSyntaxException.At("invalid repetition count range, the start must be <= the end", open, index - open);
        }

        output.Append(text + "}", open);
    }

    private uint ReadCount(int open)
    {
        SkipSpaces(open);
        int start = index;
        while (index < pattern.Length && char.IsAsciiDigit(pattern[index]))
        {
            index++;
        }

        if (index == start)
        {
            throw RegexSyntaxException.At("repetition quantifier expects a valid decimal", start, 1);
        }

        if (!uint.TryParse(pattern.AsSpan(start, index - start), NumberStyles.None, CultureInfo.InvariantCulture, out uint count) || count == uint.MaxValue)
        {
            throw RegexSyntaxException.At("decimal literal invalid", start, index - start);
        }

        SkipSpaces(open);
        return count;
    }

    private void SkipSpaces(int open)
    {
        while (index < pattern.Length && char.IsWhiteSpace(pattern[index]))
        {
            index++;
        }

        if (index == pattern.Length)
        {
            throw RegexSyntaxException.At(UnclosedCount, open, index - open);
        }
    }

    private void TranslateEscape()
    {
        if (index + 1 == pattern.Length)
        {
            throw RustEscapes.EndingBackslash(index);
        }

        char letter = pattern[index + 1];
        if (letter is 'x' or 'u' or 'U')
        {
            int start = index;
            output.Append(RustEscapes.Format(RustEscapes.ReadCodePoint(pattern, ref index)), start);
        }
        else if (letter is 'p' or 'P')
        {
            output.Append(RustEscapes.ReadProperty(pattern, ref index));
        }
        else if (letter == 'b' && index + 2 < pattern.Length && pattern[index + 2] == '{')
        {
            TranslateWordBoundary();
        }
        else
        {
            TranslatePlainEscape(letter);
        }
    }

    private void TranslatePlainEscape(char letter)
    {
        if (RustEscapes.CharacterValue(letter) is null && !"dDsSwWbBAz".Contains(letter, StringComparison.Ordinal))
        {
            throw RustEscapes.Refusal(pattern, index);
        }

        output.AppendSource(pattern, index, 2);
        index += 2;
    }

    /// <summary>
    /// <c>\b{</c>: a special word boundary such as <c>\b{start}</c>, copied as it is; a name the regex
    /// crate does not know, or no closing brace, is refused; a brace not followed by a name is a repetition.
    /// </summary>
    private void TranslateWordBoundary()
    {
        int nameStart = index + 3;
        int nameEnd = nameStart;
        while (nameEnd < pattern.Length && (char.IsAsciiLetter(pattern[nameEnd]) || pattern[nameEnd] == '-'))
        {
            nameEnd++;
        }

        int end = nameEnd + 1;
        if (nameEnd == nameStart && nameStart < pattern.Length)
        {
            end = index + 2;
        }
        else if (nameEnd == pattern.Length || pattern[nameEnd] != '}')
        {
            throw RegexSyntaxException.At("found either the beginning of a special word boundary or a bounded repetition on a \\b with an opening brace, but no closing brace", index, nameEnd - index);
        }
        else if (!WordBoundaries.Contains(pattern[nameStart..nameEnd]))
        {
            throw RegexSyntaxException.At("unrecognized special word boundary assertion, valid choices are: start, end, start-half or end-half", nameStart, nameEnd - nameStart);
        }

        output.AppendSource(pattern, index, end - index);
        index = end;
    }

    private void OpenGroup()
    {
        int start = output.Length;
        bool opens = true;
        if (index + 2 < pattern.Length && pattern[index + 1] == '?')
        {
            opens = TranslateGroupPrefix();
        }
        else
        {
            output.AppendSource(pattern, index++, 1);
        }

        if (opens)
        {
            groups.Push(start);
        }

        EndAtom(-1);
    }

    /// <summary>Translates <c>(?</c> and what follows it.</summary>
    /// <returns>Whether it opens a group; a bare flag setting such as <c>(?i)</c> does not.</returns>
    private bool TranslateGroupPrefix()
    {
        int open = index;
        RefuseUnsupportedGroup(open);
        if (StartsAt(open + 2, "P<"))
        {
            return TranslateName(open, open + 4);
        }

        return pattern[open + 2] == '<' ? TranslateName(open, open + 3) : TranslateFlags(open);
    }

    private void RefuseUnsupportedGroup(int open)
    {
        if (StartsAt(open, "(?=") || StartsAt(open, "(?!"))
        {
            throw RegexSyntaxException.At(LookAround, open, 3);
        }

        if (StartsAt(open, "(?<=") || StartsAt(open, "(?<!"))
        {
            throw RegexSyntaxException.At(LookAround, open, 4);
        }

        if (StartsAt(open, "(?("))
        {
            throw RegexSyntaxException.At(UnrecognizedFlag, open + 2, 1);
        }
    }

    private bool StartsAt(int at, string value) => string.CompareOrdinal(pattern, at, value, 0, value.Length) == 0;

    /// <summary>A named group, <c>(?P&lt;name&gt;</c> or <c>(?&lt;name&gt;</c>, written as .NET's <c>(?&lt;name&gt;</c>.</summary>
    private bool TranslateName(int open, int nameStart)
    {
        int close = pattern.IndexOf('>', nameStart);
        output.Append("(?<", open);
        index = nameStart;
        if (close <= nameStart)
        {
            // An empty or unclosed name: .NET refuses it too.
            return true;
        }

        string name = pattern[nameStart..close];
        if (names.TryGetValue(name, out int first))
        {
            throw new RegexSyntaxException("duplicate capture group name", [new Range(first, first + name.Length), new Range(nameStart, close)]);
        }

        names[name] = nameStart;
        output.AppendSource(pattern, nameStart, close + 1 - nameStart);
        index = close + 1;
        return true;
    }

    /// <summary>
    /// Flags, <c>(?flags)</c> or <c>(?flags:</c>. .NET knows <c>i</c>, <c>m</c>, <c>s</c> and <c>x</c>;
    /// <c>U</c> only swaps greed, <c>u</c> and <c>R</c> do not change which names match, so they are dropped.
    /// </summary>
    private bool TranslateFlags(int open)
    {
        int flagsLength = pattern.AsSpan(open + 2).IndexOfAnyExcept("imsxuUR-");
        if (flagsLength <= 0)
        {
            // Cut short, empty or not flags at all: .NET reports it, or a non-capturing group.
            return TranslateOtherGroup(open, flagsLength);
        }

        int end = open + 2 + flagsLength;
        bool scoped = pattern[end] == ':';
        if (!scoped && pattern[end] != ')')
        {
            throw RegexSyntaxException.At(UnrecognizedFlag, end, 1);
        }

        string kept = new string(pattern.AsSpan(open + 2, flagsLength).ToArray().Where(flag => "imsx-".Contains(flag, StringComparison.Ordinal)).ToArray()).TrimEnd('-');
        string written = kept.Length == 0 ? (scoped ? "(?:" : string.Empty) : "(?" + kept + pattern[end];
        output.Append(written, open);
        index = end + 1;
        return scoped;
    }

    private bool TranslateOtherGroup(int open, int flagsLength)
    {
        char next = pattern[open + 2];
        if (flagsLength == 0 && next != ':' && next != ')')
        {
            throw RegexSyntaxException.At(UnrecognizedFlag, open + 2, 1);
        }

        output.AppendSource(pattern, open, 2);
        index = open + 2;
        return true;
    }

    private void CloseGroup()
    {
        output.AppendSource(pattern, index++, 1);
        EndAtom(groups.Count > 0 ? groups.Pop() : -1);
    }
}
