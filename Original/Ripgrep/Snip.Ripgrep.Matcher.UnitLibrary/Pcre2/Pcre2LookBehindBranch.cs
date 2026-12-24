namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// An alternative of a look-behind as .NET can match it. .NET tries look-behinds from their end back, PCRE2 goes back by a length and then
/// matches forward, from the greatest length to the least. What is captured, and what an atomic group takes, depends on that.
/// </summary>
/// <param name="Length">How many characters to go back before matching forward; null when matching back finds the same.</param>
/// <param name="Node">What to match.</param>
internal readonly record struct Pcre2LookBehindBranch(long? Length, Pcre2Node Node)
{
    /// <summary>The most alternatives one is split into.</summary>
    private const int MostParts = 100;

    private static readonly HashSet<Type> MatchedForward = [typeof(Pcre2BackReference), typeof(Pcre2Conditional), typeof(Pcre2LineBreak)];

    /// <summary>Splits an alternative that must be matched forward into one for each length it can have.</summary>
    /// <param name="branch">The alternative.</param>
    /// <param name="lengths">The lengths of the pattern's parts.</param>
    /// <returns>The alternatives, in the order to try them; null when .NET cannot match this one as PCRE2 does.</returns>
    public static IReadOnlyList<Pcre2LookBehindBranch>? Split(Pcre2Node branch, Pcre2Lengths lengths)
    {
        if (!NeedsForwardMatch(branch))
        {
            return [new Pcre2LookBehindBranch(null, branch)];
        }

        // Sorting keeps the order of alternatives of one length.
        return ByLength(branch, lengths) is List<Pcre2Node> parts
            ? [.. parts.Select(part => new Pcre2LookBehindBranch(lengths.Of(part).Least, part)).OrderByDescending(part => part.Length)]
            : null;
    }

    private static bool NeedsForwardMatch(Pcre2Node node) => IsMatchedForward(node) || Pcre2Lengths.PartsOf(node).Any(NeedsForwardMatch);

    private static bool IsMatchedForward(Pcre2Node node) => node switch
    {
        Pcre2Group group => group.Number > 0 || group.Kind == Pcre2GroupKind.Atomic,
        Pcre2Repetition repetition => repetition.Kind == Pcre2RepetitionKind.Possessive,
        _ => MatchedForward.Contains(node.GetType()),
    };

    /// <summary>A part as alternatives of one length each, in the order a match forward tries them; null when it cannot be split so.</summary>
    private static List<Pcre2Node>? ByLength(Pcre2Node node, Pcre2Lengths lengths)
    {
        (long least, long? most) = lengths.Of(node);
        if (least == most)
        {
            return [node];
        }

        List<Pcre2Node>? parts = node switch
        {
            Pcre2Group { Kind: Pcre2GroupKind.Plain } group => SplitGroup(group, lengths),
            Pcre2Sequence sequence => SplitSequence(sequence, lengths),
            Pcre2Repetition repetition => SplitRepetition(repetition, lengths),
            _ => null,
        };
        return parts?.Count > MostParts ? null : parts;
    }

    private static List<Pcre2Node>? SplitGroup(Pcre2Group group, Pcre2Lengths lengths)
    {
        List<Pcre2Node> split = [];
        foreach (Pcre2Node branch in group.Branches)
        {
            if (ByLength(branch, lengths) is not List<Pcre2Node> parts)
            {
                return null;
            }

            split.AddRange(parts.Select(part => new Pcre2Group(group.Kind, group.Number, [part])));
        }

        return split;
    }

    private static List<Pcre2Node>? SplitSequence(Pcre2Sequence sequence, Pcre2Lengths lengths)
    {
        List<List<Pcre2Node>> split = [[]];
        foreach (Pcre2Node part in sequence.Parts)
        {
            if (split.Count > MostParts || ByLength(part, lengths) is not List<Pcre2Node> parts)
            {
                return null;
            }

            split = [.. split.SelectMany(before => parts.Select(after => (List<Pcre2Node>)[.. before, after]))];
        }

        return [.. split.Select(parts => new Pcre2Sequence(parts))];
    }

    /// <summary>Splits by the number of times, for a part of one length.</summary>
    private static List<Pcre2Node>? SplitRepetition(Pcre2Repetition repetition, Pcre2Lengths lengths)
    {
        (long least, long? most) = lengths.Of(repetition.Part);
        if (least != most || repetition.Most is not int times || times - repetition.Least > MostParts || repetition.Kind == Pcre2RepetitionKind.Possessive)
        {
            return null;
        }

        IEnumerable<int> counts = Enumerable.Range(repetition.Least, times - repetition.Least + 1);
        return
        [
            .. (repetition.Kind == Pcre2RepetitionKind.Lazy ? counts : counts.Reverse())
                .Select(count => new Pcre2Repetition(repetition.Part, count, count, Pcre2RepetitionKind.Greedy)),
        ];
    }
}
