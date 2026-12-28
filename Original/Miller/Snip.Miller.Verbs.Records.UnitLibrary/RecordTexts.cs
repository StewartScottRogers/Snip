namespace Snip.Miller.Verbs.Records;

/// <summary>
/// The texts mlr groups and matches records by (<c>pkg/mlrval/mlrmap_accessors.go</c>, <c>mlrmap_print.go</c>). A map or
/// an array in a field is written as JSON over several lines, however deeply it nests (ADR-0265).
/// </summary>
internal static class RecordTexts
{
    /// <summary>
    /// Gives the key to group a record by: the named fields' texts joined with commas, as Go's
    /// <c>GetSelectedValuesJoined</c>, in the form whose length stays in line with the values' size.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldNames">The names; none give the empty text.</param>
    /// <returns>The key, or <see langword="null"/> when the record lacks one of the fields.</returns>
    public static string? GroupingKeyOf(MillerMap record, IReadOnlyList<string> fieldNames) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => MillerValueString.KeyOf(record.Get(name)))) : null;

    /// <summary>Writes the record as <c>a=1,b=2</c>, whatever the main options' separators are, as Go's <c>ToDKVPString</c>.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text.</returns>
    /// <exception cref="MillerTextTooLongException">The text is longer than a .NET string can be.</exception>
    public static string NamesAndValues(MillerMap record)
    {
        ThrowIfTooLong(record, field => field.Key.Length + 1 + MillerValueString.LengthOf(field.Value));
        return string.Join(',', record.Select(field => $"{field.Key}={MillerValueString.Of(field.Value)}"));
    }

    /// <summary>Writes the record's values as <c>1,2</c>: Go's <c>ToNIDXString</c> joins them with commas, not spaces.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text.</returns>
    /// <exception cref="MillerTextTooLongException">The text is longer than a .NET string can be.</exception>
    public static string Values(MillerMap record)
    {
        ThrowIfTooLong(record, field => MillerValueString.LengthOf(field.Value));
        return string.Join(',', record.Select(field => MillerValueString.Of(field.Value)));
    }

    private static void ThrowIfTooLong(MillerMap record, Func<KeyValuePair<string, MillerValue>, long> lengthOf) =>
        MillerJoinedText.ThrowIfTooLong(MillerJoinedText.LengthOf(record.Select(lengthOf), 1));
}
