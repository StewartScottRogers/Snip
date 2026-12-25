using System.Text;
using System.Text.RegularExpressions;

namespace Snip.RustRegex.Structure;

/// <summary>Reads character classes such as <c>[a-z\d]</c>, and the characters and escapes that stand for a character or a class.</summary>
/// <param name="pattern">The pattern.</param>
internal sealed class RustClassReader(string pattern)
{
    /// <summary>
    /// The most ranges the different classes of a pattern may hold together: 32 MB of them. The regex crate needs more than its usual
    /// limit of 100 MB for as many.
    /// </summary>
    private const int MostRanges = 4_000_000;

    /// <summary>How deep classes are followed. It is past the regex crate's limit, so what lies deeper is refused whatever it is.</summary>
    private const int DeepestRead = 2 * RustPattern.NestingLimit;

    private static readonly Regex AsciiClass = new(@"\G\[:(?<negated>\^?)(?<name>[a-z]{1,6}):\]", RegexOptions.CultureInvariant);

    /// <summary>A class without another in it, which is looked up by its text.</summary>
    private static readonly Regex SimpleClass = new(@"\G\[\^?\]?(?:\\.|[^\[\]\\])*\]", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    // The same class or letter again and again, as in a long list of patterns, is worked out once.
    private readonly Dictionary<(string Text, RustSyntaxFlags Flags), (RustNode Node, NestedPart Nested)> classes = [];
    private readonly Dictionary<(int Character, RustSyntaxFlags Flags), RustNode> characters = [];
    private int rangesRead;

    /// <summary>Whether the classes hold more ranges than are worth keeping.</summary>
    public bool HasTooManyRanges => rangesRead > MostRanges;

    /// <summary>Reads the class at <paramref name="index"/>, and moves past it.</summary>
    /// <param name="index">Where it opens.</param>
    /// <param name="flags">The flags that hold there.</param>
    public (RustNode Node, NestedPart Nested) ReadClass(ref int index, RustSyntaxFlags flags)
    {
        string text = SimpleClass.Match(pattern, index).Value;
        if (text.Length > 0 && classes.TryGetValue((text, flags), out (RustNode Node, NestedPart Nested) known))
        {
            index += text.Length;
            return known;
        }

        (CharacterSet set, NestedPart nested) = ReadSet(ref index, flags, depth: 1);
        return classes[(text, flags)] = (RustNode.OneOf(set, !flags.IsUnicode), nested);
    }

    /// <summary>The characters of the class at <paramref name="open"/>, with Unicode and with case heeded.</summary>
    /// <param name="open">Where it opens.</param>
    public CharacterSet ReadSet(int open) => ReadSet(ref open, default(RustSyntaxFlags) with { IsUnicode = true }, depth: 1).Set;

    /// <summary>Reads the escape at <paramref name="index"/>, which is no assertion, and moves past it.</summary>
    /// <param name="index">Where its backslash is.</param>
    /// <param name="flags">The flags that hold there.</param>
    public RustNode ReadEscape(ref int index, RustSyntaxFlags flags)
    {
        (CharacterSet? set, int character) = ReadMember(ref index, flags);
        return set is null ? ToNode(character, flags) : new RustClass(set, !flags.IsUnicode);
    }

    /// <summary>Reads the character at <paramref name="index"/>, and moves past it.</summary>
    /// <param name="index">Where it is.</param>
    /// <param name="flags">The flags that hold there.</param>
    public RustNode ReadCharacter(ref int index, RustSyntaxFlags flags) => ToNode(TakeCharacter(ref index), flags);

    private RustNode ToNode(int character, RustSyntaxFlags flags)
    {
        if (!characters.TryGetValue((character, flags), out RustNode? node))
        {
            CharacterSet set = CharacterSet.Of((character, character));
            node = RustNode.OneOf(flags.IgnoresCase ? UnicodeSets.Fold(set, flags.IsUnicode) : set, isBytes: false);
            characters.Add((character, flags), node);
        }

        return node;
    }

    // Half a surrogate pair is U+FFFD.
    private int TakeCharacter(ref int index)
    {
        Rune character = Rune.TryGetRuneAt(pattern, index, out Rune read) ? read : Rune.ReplacementChar;
        index += character.Utf16SequenceLength;
        return character.Value;
    }

    private (CharacterSet Set, NestedPart Nested) ReadSet(ref int index, RustSyntaxFlags flags, int depth)
    {
        int open = index++;
        bool isNegated = Skip(ref index, '^');
        List<(int First, int Last)> members = [];
        List<NestedPart?> inner = [];

        // A ']' that comes first is a member.
        while (index < pattern.Length && (inner.Count == 0 || !Skip(ref index, ']')))
        {
            inner.Add(ReadItem(ref index, flags, depth, members));
        }

        CharacterSet set = CharacterSet.Of(members);
        rangesRead += set.Ranges.Count;
        return (Finish(set, isNegated, flags), new NestedPart(open, index, inner.Count < 2 ? inner : [new NestedPart(open + 1, index - 1, inner)]));
    }

    private static CharacterSet Finish(CharacterSet set, bool isNegated, RustSyntaxFlags flags)
    {
        CharacterSet folded = flags.IgnoresCase ? UnicodeSets.Fold(set, flags.IsUnicode) : set;
        return isNegated ? folded.Complement(LastOf(flags)) : folded;
    }

    private NestedPart? ReadItem(ref int index, RustSyntaxFlags flags, int depth, List<(int First, int Last)> members)
    {
        if (pattern[index] != '[')
        {
            ReadRange(ref index, flags, members);
            return null;
        }

        if (depth == DeepestRead)
        {
            SkipClass(ref index);
            return null;
        }

        Match ascii = AsciiClass.Match(pattern, index);
        if (AsciiClasses.Find(ascii.Groups["name"].Value) is CharacterSet named)
        {
            index += ascii.Length;
            members.AddRange((ascii.Groups["negated"].Length > 0 ? named.Complement(LastOf(flags)) : named).Ranges);
            return null;
        }

        (CharacterSet set, NestedPart nested) = ReadSet(ref index, flags, depth + 1);
        members.AddRange(set.Ranges);
        return nested;
    }

    /// <summary>Passes over a class and those in it.</summary>
    private void SkipClass(ref int index)
    {
        int open = 0;
        do
        {
            open += pattern[index] switch { '[' => 1, ']' => -1, _ => 0 };
            index = Math.Min(index + (pattern[index] == '\\' ? 2 : 1), pattern.Length);
        }
        while (open > 0 && index < pattern.Length);
    }

    private void ReadRange(ref int index, RustSyntaxFlags flags, List<(int First, int Last)> members)
    {
        (CharacterSet? set, int first) = ReadMember(ref index, flags);
        if (set is not null)
        {
            members.AddRange(set.Ranges);
            return;
        }

        int last = first;
        if (index + 1 < pattern.Length && pattern[index] == '-' && pattern[index + 1] != ']')
        {
            index++;
            last = ReadMember(ref index, flags).Character;
        }

        members.Add((first, Math.Max(first, last)));
    }

    /// <summary>Reads a character, or an escape that stands for a set.</summary>
    private (CharacterSet? Set, int Character) ReadMember(ref int index, RustSyntaxFlags flags)
    {
        if (pattern[index] != '\\' || index + 1 == pattern.Length)
        {
            return (null, TakeCharacter(ref index));
        }

        char letter = pattern[index + 1];
        if (RustEscapes.PerlClassLetters.Contains(letter, StringComparison.Ordinal))
        {
            index += 2;
            return (UnicodeSets.Perl(letter, flags.IsUnicode), 0);
        }

        return RustEscapes.PropertyLetters.Contains(letter, StringComparison.Ordinal) ? (ReadProperty(ref index), 0) : (null, ReadEscapedCharacter(ref index));
    }

    private CharacterSet ReadProperty(ref int index)
    {
        string written = RustEscapes.ReadProperty(pattern, ref index).ToString();
        return UnicodeSets.Property(written[2..].Trim('{', '}'), isNegated: written[1] == 'P');
    }

    private int ReadEscapedCharacter(ref int index)
    {
        int start = index;
        char letter = pattern[index + 1];
        if (RustEscapes.CodePointLetters.Contains(letter, StringComparison.Ordinal))
        {
            try
            {
                return RustEscapes.ReadCodePoint(pattern, ref index);
            }
            catch (RegexSyntaxException)
            {
                // The translator refuses it. Here it is taken for the letter.
            }
        }

        index = start + 1;
        int character = TakeCharacter(ref index);
        return RustEscapes.CharacterValue(letter) ?? character;
    }

    private bool Skip(ref int index, char character)
    {
        bool isNext = index < pattern.Length && pattern[index] == character;
        index += isNext ? 1 : 0;
        return isNext;
    }

    private static int LastOf(RustSyntaxFlags flags) => flags.IsUnicode ? CharacterSet.LastCodePoint : byte.MaxValue;
}
