namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>What <c>mlr stats2</c>'s flags asked for.</summary>
/// <param name="AccumulatorNames">The accumulators (<c>-a</c>).</param>
/// <param name="ValueFieldNames">The value fields, in pairs (<c>-f</c>).</param>
/// <param name="GroupByFieldNames">The group-by fields (<c>-g</c>).</param>
/// <param name="Verbose">Whether <c>-v</c> was given.</param>
/// <param name="Iterative">Whether each record gets the statistics so far (<c>-s</c>).</param>
/// <param name="HoldAndFit">Whether records are held and given fitted values (<c>--fit</c>).</param>
internal sealed record Stats2Settings(
    IReadOnlyList<string> AccumulatorNames,
    IReadOnlyList<string> ValueFieldNames,
    IReadOnlyList<string> GroupByFieldNames,
    bool Verbose,
    bool Iterative,
    bool HoldAndFit);
