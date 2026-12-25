using System.Globalization;
using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.RustRegex;

/// <summary>
/// Translates a pattern in the syntax of the Rust regex crate to a .NET regular expression that matches
/// the same names, raising the regex crate's own error for what it refuses and .NET would accept
/// (ADR-0031). What both refuse is left for .NET to report, its offset mapped back by the result.
/// </summary>
public sealed class RustRegexTranslator
{
    private const string UnrecognizedFlag = "unrecognized flag";
    private const string LookAround = "look-around, including look-ahead and look-behind, is not supported";
    private const string UnclosedCount = "unclosed counted repetition";
    private const string RepetitionOperators = "*+?{";

    private readonly string pattern;
    private readonly TranslationForm form;
    private readonly TranslationBuffer output = new();
    private readonly Stack<int> groups = new();
    private readonly Dictionary<string, int> names = new(StringComparer.Ordinal);
    private int index;
    private int atomStart = -1;
    private int repeats;
    private bool isPair;
    private bool hasDeepGroup;
    private Range? deepClass;

    private RustRegexTranslator(string pattern, TranslationForm form)
    {
        this.pattern = pattern;
        this.form = form;
    }

    /// <summary>
    /// Translates <paramref name="pattern"/>. <c>\w</c> and <c>\W</c> become classes with the word characters of the regex crate; <c>\b</c> and <c>\B</c> stay
    /// .NET's, which leave some out, since only a look-around could tell them, and .NET's linear engine has none.
    /// </summary>
    /// <returns>
    /// The .NET expression, with where each of its characters came from. Its groups and repetitions can lie in one another deeper than the regex
    /// crate allows: ask <see cref="RustPattern.FindNestingRefusal"/> before compiling it.
    /// </returns>
    /// <exception cref="RegexSyntaxException">The regex crate refuses the pattern.</exception>
    /// <exception cref="NotSupportedException">The pattern uses a class construct not yet translated.</exception>
    public static TranslationBuffer Translate(string pattern) => Translate(pattern, default);

    /// <summary>
    /// Translates <paramref name="pattern"/>, but keeps .NET's own <c>\w</c> and <c>\W</c>: for a caller that writes them otherwise where a text needs it
    /// (<see cref="RustWordCharacters"/>).
    /// </summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>What <see cref="Translate(string)"/> gives, but for those.</returns>
    /// <exception cref="RegexSyntaxException">The regex crate refuses the pattern.</exception>
    /// <exception cref="NotSupportedException">The pattern uses a class construct not yet translated.</exception>
    public static TranslationBuffer TranslateKeepingWordClasses(string pattern) => Translate(pattern, new TranslationForm(KeepsWordClasses: true));

    /// <summary>
    /// Translates <paramref name="pattern"/> as <see cref="TranslateKeepingWordClasses"/> does, but writes each character past U+FFFF as one <c>\U0001F600</c>, also in classes. .NET does not know that
    /// escape: it is for a caller that puts a character of its own in its place.
    /// </summary>
    /// <param name="pattern">A pattern that <see cref="Translate(string)"/> takes.</param>
    /// <exception cref="RegexSyntaxException">The regex crate refuses the pattern.</exception>
    /// <exception cref="NotSupportedException">The pattern uses a class construct not yet translated.</exception>
    public static TranslationBuffer TranslateKeepingCharactersWhole(string pattern) => Translate(pattern, new TranslationForm(KeepsWordClasses: true, KeepsWhole: true));

    private static TranslationBuffer Translate(string pattern, TranslationForm form)
    {
        RustRegexTranslator translator = new(pattern, form);
        while (translator.index < pattern.Length)
        {
            translator.TranslateNext();
        }

        if (translator.deepClass is Range open)
        {
            // All of the pattern was read first, since the regex crate names an error of syntax before one of depth.
            RustPattern read = RustPattern.Read(pattern, default);
            throw read.RefuseTooDeep(read.TooDeep.GetValueOrDefault(open));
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
            default:
                TranslateRepetitionOrAtom();
                break;
        }
    }

    private void TranslateRepetitionOrAtom()
    {
        if (RepetitionOperators.Contains(pattern[index], StringComparison.Ordinal))
        {
            Repeat();
        }
        else
        {
            TranslateAtom();
        }
    }

    private void EndAtom(int start)
    {
        atomStart = start;
        repeats = 0;
        isPair = false;
    }

    private void TranslateAtom()
    {
        int start = output.Length;
        bool wasPair = false;
        switch (pattern[index])
        {
            case '\\':
                wasPair = TranslateEscape();
                break;
            case '[':
                TranslateClass();
                break;
            default:
                wasPair = TranslateCharacter();
                break;
        }

        EndAtom(start);
        isPair = wasPair;
    }

    /// <summary>Copies the character at the index.</summary>
    /// <returns>Whether it was written as a surrogate pair.</returns>
    private bool TranslateCharacter()
    {
        if (!Rune.TryGetRuneAt(pattern, index, out Rune character) || character.IsBmp)
        {
            output.AppendSource(pattern, index++, 1);
            return false;
        }

        index += 2;
        return WriteCodePoint(character.Value, index - 2);
    }

    /// <summary>Writes the character that stands at <paramref name="start"/> by its code.</summary>
    /// <returns>Whether it was written as a surrogate pair.</returns>
    private bool WriteCodePoint(int codePoint, int start)
    {
        bool isSupplementary = codePoint > char.MaxValue;
        output.Append(isSupplementary && form.KeepsWhole ? RustEscapes.FormatWhole(codePoint) : RustEscapes.Format(codePoint), start);
        return isSupplementary && !form.KeepsWhole;
    }

    private void TranslateClass()
    {
        int open = index;
        index = RustClassTranslator.Translate(pattern, open, form, output, out bool isTooDeep);
        if (isTooDeep)
        {
            deepClass ??= open..(open + 1);
        }
    }

    /// <summary>A repetition operator; .NET refuses one straight after another, so the first is grouped.</summary>
    private void Repeat()
    {
        if (atomStart < 0)
        {
            throw RegexSyntaxException.At("repetition operator missing expression", index, 1);
        }

        // In groups that lie too deep it would move all that is in them, once for each.
        if (repeats > 0 && repeats < RustPattern.NestingLimit && !hasDeepGroup)
        {
            output.Insert(atomStart, "(?:");
            output.Append(")", index - 1);
        }

        GroupPair();
        int end = output.Length;
        TranslateOperator();
        if (repeats >= RustPattern.NestingLimit)
        {
            // The regex crate refuses so many. They are read, since it first refuses what is not valid, but each one written would move all before it.
            output.Truncate(end);
        }

        repeats++;
    }

    /// <summary>Puts a group around a surrogate pair that is to be repeated, of which .NET would repeat only the second half.</summary>
    private void GroupPair()
    {
        if (isPair)
        {
            output.Insert(atomStart, "(?:");
            output.Append(")", index - 1);
            isPair = false;
        }
    }

    private void TranslateOperator()
    {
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

    /// <summary>Translates the escape at the index.</summary>
    /// <returns>Whether it was written as a surrogate pair.</returns>
    private bool TranslateEscape()
    {
        if (index + 1 == pattern.Length)
        {
            throw RustEscapes.EndingBackslash(index);
        }

        char letter = pattern[index + 1];
        if (RustEscapes.CodePointLetters.Contains(letter, StringComparison.Ordinal))
        {
            int start = index;
            return WriteCodePoint(RustEscapes.ReadCodePoint(pattern, ref index), start);
        }

        if (RustEscapes.PropertyLetters.Contains(letter, StringComparison.Ordinal))
        {
            output.Append(RustEscapes.ReadProperty(pattern, ref index));
        }
        else
        {
            TranslateLetterEscape(letter);
        }

        return false;
    }

    /// <summary>A word boundary .NET lacks, written as a look-around, or another one-letter escape.</summary>
    private void TranslateLetterEscape(char letter)
    {
        int start = index;
        string? assertion = StartsAt(index, "\\b{")
            ? RustWordBoundaries.ReadSpecial(pattern, ref index)
            : RustWordBoundaries.ReadEdge(pattern, ref index);
        if (assertion is null)
        {
            TranslatePlainEscape(letter);
            return;
        }

        output.Append(form.KeepsWordClasses ? assertion : RustWordBoundaries.Extend(assertion), start);
    }

    private void TranslatePlainEscape(char letter)
    {
        if (RustEscapes.CharacterValue(letter) is null && !"dDsSwWbBAz".Contains(letter, StringComparison.Ordinal))
        {
            throw RustEscapes.Refusal(pattern, index);
        }

        if (form.WritesWord(letter))
        {
            output.Append(RustWordCharacters.Extend(pattern.Substring(index, 2)), index);
        }
        else
        {
            output.AppendSource(pattern, index, 2);
        }

        index += 2;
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
            hasDeepGroup |= groups.Count > RustPattern.NestingLimit;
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

        output.Append(WrittenFlags(pattern.Substring(open + 2, flagsLength), pattern[end]), open);
        index = end + 1;
        return scoped;
    }

    /// <summary>
    /// The .NET text of the flags <paramref name="flags"/> ended by <paramref name="terminator"/>
    /// (<c>:</c> or <c>)</c>): only the flags .NET knows, and nothing for a bare setting that keeps none.
    /// </summary>
    private static string WrittenFlags(string flags, char terminator)
    {
        string kept = string.Concat(flags.Where(flag => "imsx-".Contains(flag, StringComparison.Ordinal))).TrimEnd('-');
        if (kept.Length > 0)
        {
            return "(?" + kept + terminator;
        }

        return terminator == ':' ? "(?:" : string.Empty;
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
