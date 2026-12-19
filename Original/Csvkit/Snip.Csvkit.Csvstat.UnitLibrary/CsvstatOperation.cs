using Snip.Csvkit.Agate.Aggregations;

namespace Snip.Csvkit.Csvstat;

/// <summary>One entry of csvstat's <c>OPERATIONS</c> (<c>csvkit/utilities/csvstat.py</c> lines 14-67).</summary>
/// <param name="Name">The key: the statistic's name in <c>--csv</c> and <c>--json</c>, and <c>--&lt;name&gt;</c>'s <c>dest</c> without <c>_only</c>.</param>
/// <param name="Label">The <c>label</c> the text report prints.</param>
/// <param name="CreateAggregation">The <c>aggregation</c> for a column, or <see langword="null"/> where a <c>get_&lt;name&gt;</c> function computes it.</param>
public sealed record CsvstatOperation(string Name, string Label, Func<int, AgateAggregation>? CreateAggregation);
