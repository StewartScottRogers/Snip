using System.Text;
using Snip.Fzf.Algorithm;

namespace Snip.Fzf.Query;

/// <summary>Matches a candidate against a query's term sets, as fzf 0.76.0's <c>extendedMatch</c> and <c>iter</c>.</summary>
internal static class FzfQueryMatcher
{
    /// <summary>Matches a candidate: every term set must match; within a set, the first term that matches decides.</summary>
    /// <param name="termSets">The query's term sets.</param>
    /// <param name="candidate">The candidate.</param>
    /// <param name="settings">The settings the query was parsed with.</param>
    /// <returns>The match, or <see langword="null"/> when a term set does not match.</returns>
    public static FzfQueryMatch? Match(IReadOnlyList<IReadOnlyList<FzfQueryTerm>> termSets, string candidate, FzfQuerySettings settings)
    {
        IReadOnlyList<FzfFieldToken> input = settings.Nth.Count == 0
            ? [new FzfFieldToken(candidate, 0)]
            : FzfFieldTokenizer.SelectFields(candidate, settings.Delimiter, settings.Nth);
        List<FzfQueryOffset> offsets = [];
        List<int>? positions = settings.WithPositions ? [] : null;
        int totalScore = 0;
        foreach (IReadOnlyList<FzfQueryTerm> termSet in termSets)
        {
            TermHit? hit = MatchSet(termSet, input, settings);
            if (hit is null)
            {
                return null;
            }

            offsets.Add(hit.Offset);
            positions?.AddRange(hit.Positions);
            totalScore += hit.Score;
        }

        return new FzfQueryMatch(totalScore, offsets, positions);
    }

    private static TermHit? MatchSet(IReadOnlyList<FzfQueryTerm> termSet, IReadOnlyList<FzfFieldToken> input, FzfQuerySettings settings)
    {
        TermHit? result = null;
        foreach (FzfQueryTerm term in termSet)
        {
            TermHit? hit = MatchTerm(term, input, settings);
            if (hit is not null && !term.Inverse)
            {
                return hit;
            }

            if (hit is null && term.Inverse)
            {
                result = new TermHit(new FzfQueryOffset(0, 0), 0, []);
            }
        }

        return result;
    }

    private static TermHit? MatchTerm(FzfQueryTerm term, IReadOnlyList<FzfFieldToken> input, FzfQuerySettings settings)
    {
        Func<string, string, MatchSettings, MatchResult?> algorithm = AlgorithmFor(term.Kind, settings.FuzzyAlgorithm);
        MatchSettings matchSettings = new(settings.Scheme, term.CaseSensitive, term.Normalize, settings.Forward, settings.WithPositions);
        TermHit? hit = MatchFields(algorithm, input, term.Text, matchSettings);
        return hit is null && term.Alternative is not null ? MatchFields(algorithm, input, term.Alternative, matchSettings) : hit;
    }

    // A text of only ASCII characters folds to ASCII characters, so it never holds a pattern with another one and is not scanned for it.
    private static TermHit? MatchFields(Func<string, string, MatchSettings, MatchResult?> algorithm, IReadOnlyList<FzfFieldToken> input, string pattern, MatchSettings matchSettings)
    {
        bool patternIsAscii = Ascii.IsValid(pattern);
        foreach (FzfFieldToken field in input)
        {
            MatchResult? result = patternIsAscii || !Ascii.IsValid(field.Text) ? algorithm(field.Text, pattern, matchSettings) : null;
            if (result is not null)
            {
                int prefix = field.PrefixLength;
                IEnumerable<int> positions = result.Positions ?? Enumerable.Range(result.Start, result.End - result.Start);
                return new TermHit(new FzfQueryOffset(result.Start + prefix, result.End + prefix), result.Score, [.. positions.Select(position => position + prefix)]);
            }
        }

        return null;
    }

    private static Func<string, string, MatchSettings, MatchResult?> AlgorithmFor(FzfQueryTermKind kind, FzfFuzzyAlgorithm fuzzyAlgorithm) =>
        kind == FzfQueryTermKind.Fuzzy && fuzzyAlgorithm == FzfFuzzyAlgorithm.V1 ? FuzzyV1 : AlgorithmsByKind[(int)kind];

    // Indexed by FzfQueryTermKind, as fzf's procFun.
    private static readonly Func<string, string, MatchSettings, MatchResult?>[] AlgorithmsByKind =
    [
        MatchAlgorithms.FuzzyMatchV2,
        MatchAlgorithms.ExactMatch,
        MatchAlgorithms.ExactMatchBoundary,
        MatchAlgorithms.PrefixMatch,
        MatchAlgorithms.SuffixMatch,
        MatchAlgorithms.EqualMatch,
    ];

    private static readonly Func<string, string, MatchSettings, MatchResult?> FuzzyV1 = MatchAlgorithms.FuzzyMatchV1;

    private sealed record TermHit(FzfQueryOffset Offset, int Score, IReadOnlyList<int> Positions);
}
