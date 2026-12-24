namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>How many classes of many ranges, such as <c>\w</c>, the .NET expression for a pattern has at the most.</summary>
internal static class Pcre2WrittenClasses
{
    private const int ManyRanges = 50;

    // The class of word characters stands in it four times.
    private const int InWordBoundary = 4;

    /// <summary>The number of classes in a part, with those in copies of it.</summary>
    /// <param name="node">The part.</param>
    /// <param name="lengths">The lengths of the pattern's parts.</param>
    public static long Of(Pcre2Node node, Pcre2Lengths lengths) => node switch
    {
        Pcre2Character character => character.Characters.Set.Ranges.Count > ManyRanges ? 1 : 0,
        Pcre2Position position => OfPosition(position),
        Pcre2Repetition repetition => Math.Min(uint.MaxValue, Of(repetition.Part, lengths) * (1 + lengths.CountCopies(repetition))),
        _ => OfCondition(node, lengths) + Pcre2Lengths.PartsOf(node).Sum(part => Of(part, lengths)),
    };

    private static int OfPosition(Pcre2Position position) =>
        position.Kind is Pcre2PositionKind.WordBoundary or Pcre2PositionKind.NoWordBoundary ? InWordBoundary : 0;

    private static long OfCondition(Pcre2Node node, Pcre2Lengths lengths) =>
        node is Pcre2Conditional { LookAround: Pcre2Node condition } ? Of(condition, lengths) : 0;
}
