using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// How many bytes PCRE2 takes at least for the parts of a pattern. Patterns over its limit are refused before .NET compiles them. The numbers
/// were found by looking for the longest patterns rg 16.0.0 takes.
/// </summary>
internal static class Pcre2CompiledSize
{
    private const int ClassWithMap = 33;
    private const int Reference = 3;
    private const int Parentheses = 6;
    private const int Capture = 2;
    private const int NextBranch = 3;
    private const int OptionalCopy = 7;

    /// <summary>The bytes for a part, or for everything in it.</summary>
    /// <param name="node">The part.</param>
    public static long Of(Pcre2Node node) => node switch
    {
        Pcre2Character character => OfClass(character.Characters),
        Pcre2Group group => Parentheses + (group.Number > 0 ? Capture : 0) + OfBranches(group.Branches),
        Pcre2Sequence sequence => OfAll(sequence.Parts),
        Pcre2Repetition repetition => Repeat(repetition),
        _ => OfOther(node),
    };

    private static long OfOther(Pcre2Node node) => node switch
    {
        Pcre2Conditional conditional => Parentheses + (conditional.LookAround is Pcre2Node condition ? Of(condition) : Reference) + OfBranches(conditional.Branches),
        Pcre2BackReference or Pcre2Call => Reference,
        _ => 1,
    };

    private static long OfBranches(IReadOnlyList<Pcre2Node> branches) => OfAll(branches) + (NextBranch * (branches.Count - 1));

    private static long OfAll(IReadOnlyList<Pcre2Node> nodes) => nodes.Sum(Of);

    private static long OfClass(CharacterClass characters) => characters switch
    {
        { IsOneCharacter: true } => 1 + Encoding.UTF8.GetByteCount(char.ConvertFromUtf32(characters.Set.Ranges[0].First)),
        { IsCompact: true } => 1,
        _ => ClassWithMap,
    };

    /// <summary>A group is copied for each time it can match; one character is not.</summary>
    private static long Repeat(Pcre2Repetition repetition)
    {
        long size = Of(repetition.Part);
        if (repetition.Part is Pcre2Character or Pcre2LineBreak or Pcre2GraphemeCluster)
        {
            return size;
        }

        int optional = (repetition.Most ?? repetition.Least) - repetition.Least;
        return Math.Min(uint.MaxValue, (size * Math.Max(1, repetition.Least)) + ((size + OptionalCopy) * optional));
    }
}
