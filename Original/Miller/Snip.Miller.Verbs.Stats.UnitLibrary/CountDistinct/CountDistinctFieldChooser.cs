using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>Chooses the fields count-distinct groups a record by: the <c>-f</c>/<c>-g</c> names, or with <c>-x</c> the record's other fields in their order.</summary>
/// <param name="fieldNames">The names given.</param>
/// <param name="invert">Whether <c>-x</c> was given.</param>
internal sealed class CountDistinctFieldChooser(IReadOnlyList<string> fieldNames, bool invert)
{
    private readonly HashSet<string> excluded = new(fieldNames, StringComparer.Ordinal);

    /// <summary>Gets the field names to group <paramref name="record"/> by.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The field names.</returns>
    public IReadOnlyList<string> FieldNamesFor(MillerMap record) =>
        invert ? [.. record.Names.Where(name => !this.excluded.Contains(name))] : fieldNames;
}
