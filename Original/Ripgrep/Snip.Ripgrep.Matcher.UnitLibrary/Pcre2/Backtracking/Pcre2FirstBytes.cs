using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>
/// The byte every match of a pattern starts with, as PCRE2 finds it: a literal all alternatives begin with. PCRE2 skips to it before it tries to
/// match, which shows when a <c>(*COMMIT)</c> would otherwise give up: <c>(*COMMIT)abc</c> matches in <c>xyzabc</c>. Measured with rg 16.0.0.
/// </summary>
internal static class Pcre2FirstBytes
{
    // An empty array says that a part matches no text and what follows it decides; null says that there is no such byte.
    private static readonly byte[] Nothing = [];

    /// <summary>The bytes, one or a letter's two cases; empty when there is no one byte.</summary>
    /// <param name="root">The whole pattern.</param>
    public static IReadOnlyList<byte> Of(Pcre2Node root) => Find(root) ?? Nothing;

    private static byte[]? Find(Pcre2Node node) => node switch
    {
        Pcre2Character character => OfClass(character.Characters),
        Pcre2Sequence sequence => OfSequence(sequence),
        Pcre2Group group => group.IsLookAround ? Nothing : OfAlternatives(group.Branches),
        Pcre2Repetition repetition => OfRepetition(repetition),
        _ => OfOther(node),
    };

    // A part that may be left out says nothing, unless it matches no text anyway.
    private static byte[]? OfRepetition(Pcre2Repetition repetition)
    {
        byte[]? found = Find(repetition.Part);
        return repetition.Least > 0 || found is { Length: 0 } ? found : null;
    }

    private static byte[]? OfOther(Pcre2Node node) => node switch
    {
        Pcre2Position position => IsAnchor(position.Kind) ? null : Nothing,
        Pcre2Verb verb => verb.Kind == Pcre2VerbKind.Accept ? null : Nothing,
        Pcre2Conditional conditional => OfCondition(conditional),
        _ => null,
    };

    private static bool IsAnchor(Pcre2PositionKind kind) => kind is Pcre2PositionKind.Circumflex or Pcre2PositionKind.TextStart or Pcre2PositionKind.SearchStart;

    private static byte[]? OfCondition(Pcre2Conditional conditional)
    {
        if (conditional.IsDefinition)
        {
            return Nothing;
        }

        return conditional.Branches.Count > 1 ? OfAlternatives(conditional.Branches) : null;
    }

    private static byte[]? OfSequence(Pcre2Sequence sequence)
    {
        foreach (Pcre2Node part in sequence.Parts)
        {
            if (Find(part) is not { Length: 0 } found)
            {
                return Find(part);
            }
        }

        return Nothing;
    }

    private static byte[]? OfAlternatives(IReadOnlyList<Pcre2Node> branches)
    {
        byte[]? first = Find(branches[0]);
        return first is not null && branches.Skip(1).All(branch => Find(branch) is byte[] other && other.SequenceEqual(first)) ? first : null;
    }

    /// <summary>One character, or an ASCII letter in both cases.</summary>
    private static byte[]? OfClass(CharacterClass characters)
    {
        if (characters.IsOneCharacter)
        {
            return [FirstByteOf(characters.Set.Ranges[0].First)];
        }

        return characters.Set.Ranges is [(int upper, _), (int lower, _)] && IsAsciiCasePair(characters.Set, upper, lower)
            ? [(byte)upper, (byte)lower]
            : null;
    }

    // Whether a set of two ranges holds an ASCII letter in both cases and nothing else.
    private static bool IsAsciiCasePair(CharacterSet set, int upper, int lower) => set.Count == 2 && lower == upper + 32 && char.IsAsciiLetter((char)lower);

    /// <summary>The first byte of a character in UTF-8.</summary>
    /// <param name="codePoint">The character.</param>
    public static byte FirstByteOf(int codePoint)
    {
        Span<byte> bytes = stackalloc byte[4];
        new Rune(codePoint).EncodeToUtf8(bytes);
        return bytes[0];
    }
}
