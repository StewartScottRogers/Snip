namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>What <c>mlr top</c>'s flags asked for.</summary>
/// <param name="TopCount">How many values to print per group (<c>-n</c>).</param>
/// <param name="ValueFieldNames">The value fields (<c>-f</c>).</param>
/// <param name="GroupByFieldNames">The group-by fields (<c>-g</c>).</param>
/// <param name="ShowFullRecords">Whether to print whole records (<c>-a</c>).</param>
/// <param name="KeepLargest">Whether the largest values are kept (<c>--max</c>, the default) rather than the smallest (<c>--min</c>).</param>
/// <param name="OutputFieldName">The rank's field name (<c>-o</c>).</param>
internal sealed record TopSettings(long TopCount, IReadOnlyList<string> ValueFieldNames, IReadOnlyList<string> GroupByFieldNames, bool ShowFullRecords, bool KeepLargest, string OutputFieldName);
