using Snip.Csvkit.Agate.Aggregations;

namespace Snip.Csvkit.Csvstat;

/// <summary>csvstat's <c>OPERATIONS</c> (<c>csvkit/utilities/csvstat.py</c> lines 14-67), in order.</summary>
public static class CsvstatOperations
{
    /// <summary>Gets every operation, in the order the reports print them.</summary>
    public static IReadOnlyList<CsvstatOperation> All { get; } =
    [
        new("type", "Type of data: ", null),
        new("nulls", "Contains null values: ", column => new AgateHasNulls(column)),
        new("nonnulls", "Non-null values: ", column => new AgateCount(column)),
        new("unique", "Unique values: ", null),
        new("min", "Smallest value: ", column => new AgateMin(column)),
        new("max", "Largest value: ", column => new AgateMax(column)),
        new("sum", "Sum: ", column => new AgateSum(column)),
        new("mean", "Mean: ", column => new AgateMean(column)),
        new("median", "Median: ", column => new AgateMedian(column)),
        new("stdev", "StDev: ", column => new AgateStDev(column)),
        new("len", "Longest value: ", column => new AgateMaxLength(column)),
        new("maxprecision", "Most decimal places: ", column => new AgateMaxPrecision(column)),
        new("freq", "Most common values: ", null),
    ];

    /// <summary>Gets <c>max(len(op_data['label']) ...)</c> (csvstat.py line 278): the width every label is padded to.</summary>
    public static int LabelWidth { get; } = All.Max(operation => operation.Label.Length);
}
