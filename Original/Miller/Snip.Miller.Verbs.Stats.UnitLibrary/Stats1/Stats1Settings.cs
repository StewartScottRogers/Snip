using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>What <c>mlr stats1</c>'s flags asked for.</summary>
/// <param name="AccumulatorNames">The accumulators (<c>-a</c>).</param>
/// <param name="ValueFieldNames">The value fields (<c>-f</c>); unused when <paramref name="ValueFieldMatcher"/> is set.</param>
/// <param name="GroupByFieldNames">The group-by fields (<c>-g</c>); unused when <paramref name="GroupByFieldMatcher"/> is set.</param>
/// <param name="ValueFieldMatcher">The value-field regexes (<c>--fr</c>, <c>--fx</c>, <c>--grfx</c>), or <see langword="null"/>.</param>
/// <param name="GroupByFieldMatcher">The group-by regexes (<c>--gr</c>, <c>--gx</c>, <c>--grfx</c>), or <see langword="null"/>.</param>
/// <param name="Interpolate">Whether percentiles interpolate (<c>-i</c>).</param>
/// <param name="Iterative">Whether each record gets the statistics so far (<c>-s</c>).</param>
/// <param name="WindowSize">The sliding window's size (<c>-w</c>), or 0.</param>
internal sealed record Stats1Settings(
    IReadOnlyList<string> AccumulatorNames,
    IReadOnlyList<string> ValueFieldNames,
    IReadOnlyList<string> GroupByFieldNames,
    FieldNameMatcher? ValueFieldMatcher,
    FieldNameMatcher? GroupByFieldMatcher,
    bool Interpolate,
    bool Iterative,
    long WindowSize);
