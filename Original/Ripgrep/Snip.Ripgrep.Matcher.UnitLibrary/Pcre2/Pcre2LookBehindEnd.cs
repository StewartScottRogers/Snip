namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// Finds look-behinds that see where they end. In a look-behind of several lengths rg 16.0.0 takes the place the look-behind stands at for the
/// end of the text: <c>(?&lt;=a?$)b</c> matches in <c>ab</c>. .NET sees the text go on there.
/// </summary>
internal static class Pcre2LookBehindEnd
{
    /// <summary>The most characters a place such as <c>\Z</c> looks at: a line end of two characters, and whether anything follows it.</summary>
    private const int MostSeen = 3;

    // How many characters after it each place looks at. Those that are not here only look back.
    private static readonly Dictionary<Pcre2PositionKind, int> Seen = new()
    {
        [Pcre2PositionKind.Circumflex] = 1,
        [Pcre2PositionKind.WordBoundary] = 1,
        [Pcre2PositionKind.NoWordBoundary] = 1,
        [Pcre2PositionKind.TextEnd] = 1,
        [Pcre2PositionKind.Dollar] = MostSeen,
        [Pcre2PositionKind.TextEndOrLastLineEnd] = MostSeen,
    };

    /// <summary>Whether PCRE2 could find something else in a look-behind than .NET does, because of where it ends.</summary>
    /// <param name="lookBehind">The look-behind.</param>
    /// <param name="lengths">The lengths of the pattern's parts.</param>
    public static bool IsSeenIn(Pcre2Group lookBehind, Pcre2Lengths lengths) =>
        lookBehind.Branches.Any(branch => lengths.Of(branch).Least != lengths.Of(branch).Most) && IsSeenInAny(lookBehind.Branches, 0, lengths);

    private static bool IsSeenInAny(IEnumerable<Pcre2Node> nodes, long following, Pcre2Lengths lengths) => nodes.Any(node => IsSeen(node, following, lengths));

    /// <summary>Whether a part sees the end.</summary>
    /// <param name="node">The part.</param>
    /// <param name="following">How many characters the look-behind matches after it at least.</param>
    /// <param name="lengths">The lengths of the pattern's parts.</param>
    private static bool IsSeen(Pcre2Node node, long following, Pcre2Lengths lengths) => node switch
    {
        Pcre2Position position => following < Seen.GetValueOrDefault(position.Kind),
        Pcre2Sequence sequence => IsSeenInSequence(sequence, following, lengths),
        Pcre2Group { IsLookAhead: true } lookAhead => lookAhead.Branches.Any(branch => (lengths.Of(branch).Most ?? long.MaxValue) > following - MostSeen),
        _ => IsSeenInCondition(node, following, lengths) || IsSeenInAny(Pcre2Lengths.PartsOf(node), following, lengths),
    };

    private static bool IsSeenInCondition(Pcre2Node node, long following, Pcre2Lengths lengths) =>
        node is Pcre2Conditional { LookAround: Pcre2Node condition } && IsSeen(condition, following, lengths);

    private static bool IsSeenInSequence(Pcre2Sequence sequence, long following, Pcre2Lengths lengths)
    {
        foreach (Pcre2Node part in sequence.Parts.Reverse())
        {
            if (IsSeen(part, following, lengths))
            {
                return true;
            }

            following += lengths.Of(part).Least;
        }

        return false;
    }
}
