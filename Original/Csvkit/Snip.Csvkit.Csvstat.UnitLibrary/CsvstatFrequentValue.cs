namespace Snip.Csvkit.Csvstat;

/// <summary>One <c>{'value': ..., 'count': ...}</c> of <c>get_freq</c> (<c>csvkit/utilities/csvstat.py</c> lines 379-384).</summary>
/// <param name="Value">The value as first seen in the column, <see langword="null"/> for <c>None</c>.</param>
/// <param name="Count">How many values equal it.</param>
public sealed record CsvstatFrequentValue(object? Value, int Count);
