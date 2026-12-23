namespace Snip.Miller.Verbs.Sampling;

/// <summary>
/// Tells which group a record is in, as Miller's <c>GetSelectedValuesJoined</c>: the texts of its group-by fields, joined
/// by commas, in the form whose length stays in line with the values' size however deeply they nest (ADR-0265).
/// </summary>
/// <param name="fieldNames">The group-by field names; with none, every record is in one group.</param>
internal sealed class GroupingKey(IReadOnlyList<string> fieldNames)
{
    /// <summary>Gives a record's group.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The group's key, or <see langword="null"/> when the record lacks one of the fields and so is in no group.</returns>
    public string? Of(MillerMap record) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => MillerValueString.KeyOf(record.Get(name)))) : null;
}
