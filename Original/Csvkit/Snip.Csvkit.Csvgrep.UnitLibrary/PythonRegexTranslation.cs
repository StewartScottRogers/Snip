using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// One translation of a Python pattern to .NET: a single pass in the order of CPython 3.14's <c>re._parser</c>,
/// raising its errors at its positions. Every capturing group becomes an explicitly numbered .NET group, so
/// numbered and named back references keep Python's numbering.
/// </summary>
/// <param name="pattern">The Python pattern.</param>
internal sealed partial class PythonRegexTranslation(string pattern)
{
    private const int NothingToRepeat = -1;

    private readonly StringBuilder output = new(pattern.Length * 2);
    private readonly Stack<PythonRegexGroupFrame> frames = new();
    private readonly Dictionary<string, int> groupNames = new(StringComparer.Ordinal);
    private readonly HashSet<int> openGroups = [];
    private readonly List<(BigInteger Group, int Position)> conditionReferences = [];
    private int position;
    private int groupCount;
    private int itemStart = NothingToRepeat;
    private bool itemRepeated;
    private bool verbose;
    private bool ascii;
    private bool atStart = true;

    /// <summary>Translates the whole pattern.</summary>
    /// <returns>The .NET pattern.</returns>
    public string Run()
    {
        while (position < pattern.Length)
        {
            TranslateToken();
        }

        if (frames.Count > 0)
        {
            throw Error("missing ), unterminated subpattern", frames.Peek().PatternStart);
        }

        foreach ((BigInteger group, int referencePosition) in conditionReferences.Where(reference => reference.Group > groupCount))
        {
            throw Error($"invalid group reference {group}", referencePosition);
        }

        return output.ToString();
    }

    /// <summary><c>re.PatternError</c> with CPython's message: the position, and its line and column when the pattern has a newline.</summary>
    private PythonException Error(string message, int at)
    {
        string text = $"{message} at position {at}";
        if (pattern.Contains('\n', StringComparison.Ordinal))
        {
            string before = pattern[..at];
            int line = before.Count(character => character == '\n') + 1;
            int column = at - before.LastIndexOf('\n');
            text += $" (line {line}, column {column})";
        }

        return new PythonException(PythonRegex.PatternErrorTypeName, text);
    }

    private bool Peek(char expected) => position < pattern.Length && pattern[position] == expected;

    private void TranslateToken()
    {
        char character = pattern[position];
        if (verbose && SkipVerboseSpace(character))
        {
            return;
        }

        if (!TranslateStructure(character) && !TranslateRepeat(character))
        {
            TranslateAtom(character);
        }
    }

    /// <summary>Skips whitespace and a <c>#</c> comment in verbose mode.</summary>
    private bool SkipVerboseSpace(char character)
    {
        if (character == '#')
        {
            int end = pattern.IndexOf('\n', position);
            position = end < 0 ? pattern.Length : end + 1;
            return true;
        }

        bool space = " \t\n\r\v\f".Contains(character, StringComparison.Ordinal);
        position += space ? 1 : 0;
        return space;
    }

    private bool TranslateStructure(char character)
    {
        switch (character)
        {
            case '(':
                OpenGroup();
                return true;
            case ')':
                CloseGroup();
                return true;
            case '|':
                Alternate();
                return true;
            default:
                return false;
        }
    }

    private bool TranslateRepeat(char character)
    {
        if (character == '{')
        {
            TranslateBraces();
            return true;
        }

        if (character is '*' or '+' or '?')
        {
            position++;
            ApplyRepeat(position - 1, character.ToString());
            return true;
        }

        return false;
    }

    private void TranslateAtom(char character)
    {
        switch (character)
        {
            case '[':
                TranslateClass();
                break;
            case '\\':
                TranslateEscape();
                break;
            case '^' or '$':
                position++;
                AppendAnchor(character.ToString());
                break;
            default:
                AppendAtom(ReadLiteral());
                break;
        }
    }

    /// <summary>A literal character, or <c>.</c>; an astral character is grouped so a repeat takes both its halves.</summary>
    private string ReadLiteral()
    {
        char character = pattern[position];
        position++;
        if (char.IsHighSurrogate(character) && position < pattern.Length && char.IsLowSurrogate(pattern[position]))
        {
            position++;
            return $"(?:{character}{pattern[position - 1]})";
        }

        return character.ToString();
    }

    private void AppendAtom(string atom)
    {
        itemStart = output.Length;
        itemRepeated = false;
        atStart = false;
        output.Append(atom);
    }

    private void AppendAnchor(string anchor)
    {
        output.Append(anchor);
        itemStart = NothingToRepeat;
        itemRepeated = false;
        atStart = false;
    }

    private void Alternate()
    {
        if (frames.TryPeek(out PythonRegexGroupFrame? frame) && frame.Conditional && ++frame.Alternations > 1)
        {
            throw Error("conditional backref with more than two branches", position);
        }

        position++;
        AppendAnchor("|");
    }

    /// <summary>
    /// <c>{m,n}</c> and its forms: <c>{}</c> and anything that does not close as a repeat are a literal <c>{</c>;
    /// an empty minimum is 0 and an empty maximum unbounded.
    /// </summary>
    private void TranslateBraces()
    {
        int here = position;
        position++;
        string? repeat = ReadBraceRepeat(here);
        if (repeat is null)
        {
            position = here + 1;
            AppendAtom(@"\{");
            return;
        }

        ApplyRepeat(here, repeat);
    }

    /// <summary>Reads the rest of a <c>{m,n}</c> repeat as .NET writes it, or <see langword="null"/> when it is a literal <c>{</c>.</summary>
    private string? ReadBraceRepeat(int here)
    {
        if (Peek('}'))
        {
            return null;
        }

        string low = ReadDigits();
        bool comma = Peek(',');
        string high = comma ? ReadDigitsAfterComma() : low;
        if (!Peek('}'))
        {
            return null;
        }

        position++;
        CheckRepeatOrder(here, low, high);
        return comma ? $"{{{(low.Length == 0 ? "0" : low)},{high}}}" : $"{{{low}}}";
    }

    private void CheckRepeatOrder(int here, string low, string high)
    {
        if (low.Length > 0 && high.Length > 0 && Parse(high) < Parse(low))
        {
            throw Error("min repeat greater than max repeat", here + 1);
        }
    }

    private static BigInteger Parse(string digits) => BigInteger.Parse(digits, CultureInfo.InvariantCulture);

    private string ReadDigits()
    {
        int start = position;
        while (position < pattern.Length && char.IsAsciiDigit(pattern[position]))
        {
            position++;
        }

        return pattern[start..position];
    }

    private string ReadDigitsAfterComma()
    {
        position++;
        return ReadDigits();
    }

    /// <summary>Applies a repeat to the last item, with its lazy <c>?</c> or possessive <c>+</c> (an atomic group in .NET).</summary>
    private void ApplyRepeat(int here, string repeat)
    {
        if (itemStart == NothingToRepeat)
        {
            throw Error("nothing to repeat", here);
        }

        if (itemRepeated)
        {
            throw Error("multiple repeat", here);
        }

        output.Append(repeat);
        if (Peek('?'))
        {
            output.Append('?');
            position++;
        }
        else if (Peek('+'))
        {
            output.Insert(itemStart, "(?>").Append(')');
            position++;
        }

        itemRepeated = true;
    }

    private void PushFrame(int start, string opening, int? number, bool conditional = false)
    {
        frames.Push(new PythonRegexGroupFrame(start, output.Length, number, verbose, ascii, conditional));
        output.Append(opening);
        itemStart = NothingToRepeat;
        itemRepeated = false;
        atStart = false;
    }

    private void CloseGroup()
    {
        if (frames.Count == 0)
        {
            throw Error("unbalanced parenthesis", position);
        }

        PythonRegexGroupFrame frame = frames.Pop();
        output.Append(')');
        position++;
        if (frame.Number is int number)
        {
            openGroups.Remove(number);
        }

        verbose = frame.Verbose;
        ascii = frame.Ascii;
        itemStart = frame.OutputStart;
        itemRepeated = false;
    }

    private void OpenGroup()
    {
        int start = position;
        position++;
        if (!Peek('?'))
        {
            OpenCapture(start, null);
            return;
        }

        position++;
        if (position >= pattern.Length)
        {
            throw Error("unexpected end of pattern", position);
        }

        OpenExtension(start, pattern[position]);
    }

    private void OpenExtension(int start, char kind)
    {
        if (":>=!".Contains(kind, StringComparison.Ordinal))
        {
            position++;
            PushFrame(start, "(?" + kind, null);
            return;
        }

        if (Extensions.TryGetValue(kind, out Action<PythonRegexTranslation, int>? open))
        {
            open(this, start);
            return;
        }

        OpenFlags(start, kind);
    }

    /// <summary>The extensions after <c>(?</c> other than the plain groups and the flags, by their first character.</summary>
    private static readonly Dictionary<char, Action<PythonRegexTranslation, int>> Extensions = new()
    {
        ['P'] = (translation, start) => translation.OpenPythonExtension(start),
        ['#'] = (translation, start) => translation.SkipComment(start),
        ['<'] = (translation, start) => translation.OpenLookbehind(start),
        ['('] = (translation, start) => translation.OpenConditional(start),
    };

    private void OpenCapture(int start, string? name)
    {
        int number = groupCount + 1;
        if (name is not null && groupNames.TryGetValue(name, out int previous))
        {
            throw Error($"redefinition of group name {Repr(name)} as group {number}; was group {previous}", position - name.Length - 1);
        }

        groupCount = number;
        if (name is not null)
        {
            groupNames[name] = number;
        }

        openGroups.Add(number);
        PushFrame(start, $"(?<{number}>", number);
    }

    private void SkipComment(int start)
    {
        int end = pattern.IndexOf(')', position);
        if (end < 0)
        {
            throw Error("missing ), unterminated comment", start);
        }

        position = end + 1;
    }

    private void OpenLookbehind(int start)
    {
        position++;
        if (position >= pattern.Length)
        {
            throw Error("unexpected end of pattern", position);
        }

        char kind = pattern[position];
        if (kind is not ('=' or '!'))
        {
            throw Error("unknown extension ?<" + kind, start + 1);
        }

        position++;
        PushFrame(start, "(?<" + kind, null);
    }

    /// <summary><c>(?P&lt;name&gt;...)</c>, <c>(?P=name)</c>, or CPython's error for any other <c>(?P</c>.</summary>
    private void OpenPythonExtension(int start)
    {
        position++;
        if (position >= pattern.Length)
        {
            throw Error("unexpected end of pattern", position);
        }

        char kind = pattern[position];
        position++;
        if (kind == '<')
        {
            OpenCapture(start, ReadGroupName('>'));
        }
        else if (kind == '=')
        {
            AppendGroupReference(ReadGroupName(')'));
        }
        else
        {
            throw Error("unknown extension ?P" + kind, start + 1);
        }
    }

    private void AppendGroupReference(string name)
    {
        int nameStart = position - name.Length - 1;
        if (!groupNames.TryGetValue(name, out int number))
        {
            throw Error($"unknown group name {Repr(name)}", nameStart);
        }

        if (openGroups.Contains(number))
        {
            throw Error("cannot refer to an open group", nameStart);
        }

        AppendAtom($@"\k<{number}>");
    }

    /// <summary><c>(?(id/name)yes|no)</c>: a group number or the name of a group defined before it.</summary>
    private void OpenConditional(int start)
    {
        position++;
        string name = ReadGroupName(')', checkIdentifier: false);
        int nameStart = position - name.Length - 1;
        int number = IsIdentifier(name) ? LookUpConditionName(name, nameStart) : ParseConditionNumber(name, nameStart);
        PushFrame(start, $"(?({number})", null, conditional: true);
    }

    private int LookUpConditionName(string name, int nameStart) =>
        groupNames.TryGetValue(name, out int number) ? number : throw Error($"unknown group name {Repr(name)}", nameStart);

    private int ParseConditionNumber(string name, int nameStart)
    {
        if (!name.All(char.IsAsciiDigit))
        {
            throw Error($"bad character in group name {Repr(name)}", nameStart);
        }

        BigInteger value = Parse(name);
        if (value.IsZero)
        {
            throw Error("bad group number", nameStart);
        }

        conditionReferences.Add((value, nameStart));
        return value <= int.MaxValue ? (int)value : int.MaxValue;
    }

    /// <summary>CPython's <c>getuntil(terminator, "group name")</c> and, for a name it defines or refers to by name, <c>str.isidentifier</c>.</summary>
    private string ReadGroupName(char terminator, bool checkIdentifier = true)
    {
        int start = position;
        int end = pattern.IndexOf(terminator, position);
        if (end < 0)
        {
            throw position == pattern.Length
                ? Error("missing group name", position)
                : Error($"missing {terminator}, unterminated name", start);
        }

        if (end == start)
        {
            throw Error("missing group name", start);
        }

        string name = pattern[start..end];
        position = end + 1;
        if (checkIdentifier && !IsIdentifier(name))
        {
            throw Error($"bad character in group name {Repr(name)}", start);
        }

        return name;
    }

    private static bool IsIdentifier(string name) =>
        (char.IsLetter(name[0]) || name[0] == '_') && name.All(character => char.IsLetterOrDigit(character) || character == '_' || IsJoiningMark(character));

    private static bool IsJoiningMark(char character) => CharUnicodeInfo.GetUnicodeCategory(character)
        is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation;

    private static string Repr(string text) => Arguments.Input.PythonStrings.Repr(text);
}
