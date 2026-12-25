using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.RustRegex;

/// <summary>
/// Translates one regex crate character class to .NET's syntax: nested classes are united, ASCII
/// classes such as <c>[:alpha:]</c> are spelled out, a range end of <c>[</c> is a literal, and the
/// ranges and escapes the regex crate refuses raise its error.
/// </summary>
internal sealed class RustClassTranslator
{
    /// <summary>Why a class holding set operations or deeper negated nesting is refused.</summary>
    public const string SetOperationsNotSupported = "snip does not yet translate character class set operations (&&, --, ~~) or a negated class nested in a negated class";

    /// <summary>The length of <c>^xdigit:]</c>, so that the end of a name is not looked for all through the pattern.</summary>
    private const int LongestAsciiClassEnd = 9;

    private const string RangeBoundary = "invalid range boundary, must be a literal";

    /// <summary>The letters of the assertion escapes, such as <c>\b</c> and <c>\&lt;</c>, which the regex crate refuses in a class.</summary>
    private const string AssertionLetters = "<>AzbB";

    private static readonly Dictionary<string, string> AsciiClasses = new(StringComparer.Ordinal)
    {
        ["alnum"] = "0-9A-Za-z",
        ["alpha"] = "A-Za-z",
        ["ascii"] = "\\x00-\\x7F",
        ["blank"] = "\\t ",
        ["cntrl"] = "\\x00-\\x1F\\x7F",
        ["digit"] = "0-9",
        ["graph"] = "!-~",
        ["lower"] = "a-z",
        ["print"] = " -~",
        ["punct"] = "!-/:-@\\[-`{-~",
        ["space"] = "\\t\\n\\v\\f\\r ",
        ["upper"] = "A-Z",
        ["word"] = "0-9A-Za-z_",
        ["xdigit"] = "0-9A-Fa-f",
    };

    private readonly string pattern;
    private readonly TranslationForm form;
    private int index;
    private bool isTooDeep;
    private bool hasSupplementary;

    private RustClassTranslator(string pattern, int open, TranslationForm form)
    {
        this.pattern = pattern;
        this.form = form;
        index = open;
    }

    /// <summary>Translates the class opening at <paramref name="open"/> into <paramref name="output"/>.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="open">Where the class opens.</param>
    /// <param name="form">What is written for the caller to change.</param>
    /// <param name="output">What the class is written to, unless it is too deep.</param>
    /// <param name="isTooDeep">Whether classes lie in one another deeper than the regex crate allows. Their syntax was read all the same.</param>
    /// <returns>The index just past the class.</returns>
    public static int Translate(string pattern, int open, TranslationForm form, TranslationBuffer output, out bool isTooDeep)
    {
        RustClassTranslator translator = new(pattern, open, form);
        OpenClass read = translator.ReadClass();
        isTooDeep = translator.isTooDeep;
        if (!isTooDeep)
        {
            translator.Write(read, output);
        }

        return translator.index;
    }

    private void Write(OpenClass read, TranslationBuffer output)
    {
        if (!hasSupplementary || form.KeepsWhole)
        {
            Write(read.IsNegated, read.Parts, output, read.Start, string.Empty);
            return;
        }

        // Its pairs of surrogates cannot stand in a .NET class: each is a choice beside it, and no surrogate may match alone.
        string pairs = SurrogatePairs.Write(new RustClassReader(pattern).ReadSet(read.Start));
        output.Append("(?:" + pairs, read.Start);
        if (read.IsNegated || read.Parts.Members.Length + read.Parts.Complements.Count > 0)
        {
            output.Append(pairs.Length > 0 ? "|" : string.Empty, read.Start);
            Write(read.IsNegated, read.Parts, output, read.Start, SurrogatePairs.All);
        }

        output.Append(")", read.Start);
    }

    /// <summary>Reads a class and those in it. The open ones are on a stack of their own, so that no depth fills the call stack.</summary>
    private OpenClass ReadClass()
    {
        Stack<OpenClass> outer = new();
        OpenClass current = Open();
        while (!TryClose(current) || outer.Count > 0)
        {
            if (current.IsClosed)
            {
                OpenClass nested = current;
                current = outer.Pop();
                AddNested(current.Parts, nested);
            }
            else if (ReadsItem(current))
            {
                outer.Push(current);
                current = Open();
                isTooDeep |= outer.Count >= RustPattern.NestingLimit;
            }
        }

        return current;
    }

    private OpenClass Open()
    {
        int open = index++;
        return new OpenClass(open, TrySkip('^'));
    }

    /// <summary>Moves past the <c>]</c> that ends <paramref name="current"/>, when it is next. As the first item it is a literal.</summary>
    private bool TryClose(OpenClass current)
    {
        current.IsClosed = current.HasItem && TrySkip(']');
        return current.IsClosed;
    }

    /// <summary>Moves past <paramref name="character"/> when it is next.</summary>
    private bool TrySkip(char character)
    {
        bool next = index < pattern.Length && pattern[index] == character;
        index += next ? 1 : 0;
        return next;
    }

    /// <summary>Reads an item of <paramref name="current"/>, refusing the pattern's end.</summary>
    /// <returns>Whether the item is a class that opens here, which is left to be read.</returns>
    private bool ReadsItem(OpenClass current)
    {
        if (index >= pattern.Length)
        {
            throw RegexSyntaxException.At("unclosed character class", current.Start, 1);
        }

        current.HasItem = true;
        if (IsSetOperator(index))
        {
            SkipSetOperator();
            return false;
        }

        if (pattern[index] == '[')
        {
            return !TryReadAsciiClass(current.Parts);
        }

        ReadMemberOrRange(current.Parts);
        return false;
    }

    /// <summary>Passes over a set operator in a class that is refused for its depth; any other is not supported.</summary>
    private void SkipSetOperator() => index += isTooDeep ? 2 : throw new NotSupportedException(SetOperationsNotSupported);

    private void ReadMemberOrRange(ClassParts parts)
    {
        int start = index;
        ClassMember low = ReadMember();
        if (!IsRangeDash())
        {
            AddMember(parts, low, start);
            return;
        }

        ReadRange(parts, low, start);
    }

    private void ReadRange(ClassParts parts, ClassMember low, int start)
    {
        if (low.Text is not null)
        {
            throw RegexSyntaxException.At(RangeBoundary, start, index - start);
        }

        int highStart = ++index;
        ClassMember high = ReadMember();
        if (high.Text is not null)
        {
            throw RegexSyntaxException.At(RangeBoundary, highStart, index - highStart);
        }

        if (low.CodePoint > high.CodePoint)
        {
            throw RegexSyntaxException.At("invalid character class range, the start must be <= the end", start, index - start);
        }

        AddCharacters(parts, low.CodePoint, high.CodePoint, start);
    }

    private void AddCharacters(ClassParts parts, int first, int last, int start)
    {
        foreach ((int from, int to) in SurrogatePairs.WithoutThem(first, last))
        {
            parts.Members.Append(RustEscapes.Format(from) + (to > from ? "-" + RustEscapes.Format(to) : string.Empty), start);
        }

        if (last > char.MaxValue)
        {
            hasSupplementary = true;
            string whole = RustEscapes.FormatWhole(Math.Max(first, char.MaxValue + 1)) + (last > first ? "-" + RustEscapes.FormatWhole(last) : string.Empty);
            parts.Members.Append(form.KeepsWhole ? whole : string.Empty, start);
        }
    }

    private bool IsRangeDash() =>
        index + 1 < pattern.Length && pattern[index] == '-' && pattern[index + 1] != ']' && !IsSetOperator(index);

    private bool IsSetOperator(int at) =>
        at + 1 < pattern.Length && pattern[at] is '&' or '-' or '~' && pattern[at + 1] == pattern[at];

    private ClassMember ReadMember()
    {
        if (pattern[index] != '\\')
        {
            // Half a surrogate pair is no character, and stands for U+FFFD.
            Rune character = Rune.TryGetRuneAt(pattern, index, out Rune read) ? read : Rune.ReplacementChar;
            index += character.Utf16SequenceLength;
            return new ClassMember(character.Value, null);
        }

        if (index + 1 == pattern.Length)
        {
            throw RustEscapes.EndingBackslash(index);
        }

        return ReadEscape(pattern[index + 1]);
    }

    private ClassMember ReadEscape(char letter)
    {
        if (RustEscapes.CodePointLetters.Contains(letter, StringComparison.Ordinal))
        {
            return new ClassMember(RustEscapes.ReadCodePoint(pattern, ref index), null);
        }

        if (RustEscapes.PropertyLetters.Contains(letter, StringComparison.Ordinal))
        {
            return new ClassMember(0, RustEscapes.ReadProperty(pattern, ref index));
        }

        return ReadOneLetterEscape(letter);
    }

    /// <summary>A Perl class such as <c>\d</c>, copied, or an escaped character.</summary>
    private ClassMember ReadOneLetterEscape(char letter)
    {
        if (RustEscapes.PerlClassLetters.Contains(letter, StringComparison.Ordinal))
        {
            return ReadPerlClass(letter);
        }

        if (AssertionLetters.Contains(letter, StringComparison.Ordinal))
        {
            return ReadAssertion();
        }

        int value = RustEscapes.CharacterValue(letter) ?? throw RustEscapes.Refusal(pattern, index);
        index += 2;
        return new ClassMember(value, null);
    }

    private ClassMember ReadPerlClass(char letter)
    {
        TranslationBuffer text = new();
        if (form.WritesWord(letter))
        {
            text.Append(RustWordCharacters.ExtendMembers(pattern.Substring(index, 2)), index);
        }
        else
        {
            text.AppendSource(pattern, index, 2);
        }

        index += 2;
        return new ClassMember(0, text);
    }

    /// <summary>
    /// An assertion escape such as <c>\b</c> or <c>\b{start}</c>, read whole: the regex crate refuses it
    /// in a class, as a range boundary when it is one and as an escape when it is alone.
    /// </summary>
    private ClassMember ReadAssertion()
    {
        int start = index;
        if (string.CompareOrdinal(pattern, index, "\\b{", 0, 3) != 0 || RustWordBoundaries.ReadSpecial(pattern, ref index) is null)
        {
            index = start + 2;
        }

        return new ClassMember(0, new TranslationBuffer(), IsAssertion: true);
    }

    private void AddMember(ClassParts parts, ClassMember member, int start)
    {
        if (member.IsAssertion)
        {
            throw RegexSyntaxException.At("invalid escape sequence found in character class", start, index - start);
        }

        if (member.Text is not null)
        {
            parts.Members.Append(member.Text);
            return;
        }

        AddCharacters(parts, member.CodePoint, member.CodePoint, start);
    }

    private void AddNested(ClassParts parts, OpenClass nested)
    {
        if (isTooDeep)
        {
            // Nothing is written of such a class, and copying what it holds once for each level would take too long.
            return;
        }

        if (!nested.IsNegated)
        {
            parts.Members.Append(nested.Parts.Members);
            parts.Complements.AddRange(nested.Parts.Complements);
            return;
        }

        parts.Complements.Add(nested.Parts.Complements.Count == 0 ? nested.Parts.Members : throw new NotSupportedException(SetOperationsNotSupported));
    }

    private bool TryReadAsciiClass(ClassParts parts)
    {
        int open = index;
        int close = AsciiClassClose(open);
        string name = close < 0 ? string.Empty : pattern[(open + 2)..close];
        bool negated = name.StartsWith('^');
        if (!AsciiClasses.TryGetValue(negated ? name[1..] : name, out string? members))
        {
            return false;
        }

        TranslationBuffer text = new();
        text.Append(members, open);
        if (negated)
        {
            parts.Complements.Add(text);
        }
        else
        {
            parts.Members.Append(text);
        }

        index = close + 2;
        return true;
    }

    /// <summary>The index of the <c>:]</c> closing the ASCII class opening at <paramref name="open"/> with <c>[:</c>, or -1.</summary>
    private int AsciiClassClose(int open) =>
        string.CompareOrdinal(pattern, open, "[:", 0, 2) == 0
            ? pattern.IndexOf(":]", open + 2, Math.Min(LongestAsciiClassEnd, pattern.Length - open - 2), StringComparison.Ordinal)
            : -1;

    /// <summary>Writes a class for .NET.</summary>
    /// <param name="negated">Whether it is negated.</param>
    /// <param name="parts">What is in it.</param>
    /// <param name="output">What it is written to.</param>
    /// <param name="open">Where it opens in the pattern.</param>
    /// <param name="leftOut">Members that must not match whatever the class holds.</param>
    private static void Write(bool negated, ClassParts parts, TranslationBuffer output, int open, string leftOut)
    {
        if (negated)
        {
            WriteNegated(parts, output, open, leftOut);
            return;
        }

        if (parts.Complements.Count == 0)
        {
            WriteMembers(parts, output, open, leftOut);
            return;
        }

        output.Append("(?:", open);
        string separator = string.Empty;
        if (parts.Members.Length > 0)
        {
            WriteMembers(parts, output, open, leftOut);
            separator = "|";
        }

        foreach (TranslationBuffer complement in parts.Complements)
        {
            output.Append(separator, open);
            WriteClass("[^" + leftOut, complement, output, open);
            separator = "|";
        }

        output.Append(")", open);
    }

    private static void WriteMembers(ClassParts parts, TranslationBuffer output, int open, string leftOut)
    {
        output.Append("[", open);
        output.Append(parts.Members);
        output.Append(leftOut.Length > 0 ? $"-[{leftOut}]]" : "]", open);
    }

    private static void WriteNegated(ClassParts parts, TranslationBuffer output, int open, string leftOut)
    {
        if (parts.Complements.Count == 0)
        {
            WriteClass("[^" + leftOut, parts.Members, output, open);
            return;
        }

        if (parts.Complements.Count > 1)
        {
            throw new NotSupportedException(SetOperationsNotSupported);
        }

        // Not (members or not C) is C without the members.
        output.Append("[", open);
        output.Append(parts.Complements[0]);
        if (parts.Members.Length + leftOut.Length > 0)
        {
            WriteClass("-[" + leftOut, parts.Members, output, open);
        }

        output.Append("]", open);
    }

    private static void WriteClass(string opening, TranslationBuffer members, TranslationBuffer output, int open)
    {
        output.Append(opening, open);
        output.Append(members);
        output.Append("]", open);
    }

    /// <summary>
    /// One class member: a character, the .NET text of a class escape such as <c>\d</c>, or an assertion
    /// escape the regex crate refuses in a class.
    /// </summary>
    private readonly record struct ClassMember(int CodePoint, TranslationBuffer? Text, bool IsAssertion = false);

    /// <summary>A class whose end has not been read, or only just.</summary>
    /// <param name="start">Where it opens.</param>
    /// <param name="isNegated">Whether it is negated.</param>
    private sealed class OpenClass(int start, bool isNegated)
    {
        public int Start { get; } = start;

        public bool IsNegated { get; } = isNegated;

        public ClassParts Parts { get; } = new();

        public bool HasItem { get; set; }

        public bool IsClosed { get; set; }
    }

    /// <summary>A class's united members, and the members of each negated class nested in it.</summary>
    private sealed class ClassParts
    {
        public TranslationBuffer Members { get; } = new();

        public List<TranslationBuffer> Complements { get; } = [];
    }
}
