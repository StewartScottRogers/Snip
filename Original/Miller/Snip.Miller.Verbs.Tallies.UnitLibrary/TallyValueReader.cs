namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Reads field values as these verbs' Go code does: the grouping key of several fields (<c>GetSelectedValuesJoined</c>),
/// and a number or the end of the run (<c>GetNumericToFloatValueOrDie</c>). A map or an array may nest as deep as the
/// input likes (ADR-0265).
/// </summary>
internal static class TallyValueReader
{
    /// <summary>Joins the named fields' texts with commas, in the form whose length stays in line with the values' size.</summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldNames">The field names; none gives the empty key.</param>
    /// <returns>The key, or <see langword="null"/> when the record lacks one of the fields.</returns>
    public static string? GroupingKeyOf(MillerMap record, IReadOnlyList<string> fieldNames) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => MillerValueString.KeyOf(record.Get(name)))) : null;

    /// <summary>Gets a number as a float.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The float.</returns>
    /// <exception cref="VerbStoppedException">The value is not a number; mlr's message has no newline at its end.</exception>
    /// <exception cref="MillerTextTooLongException">The value is not a number, and its text is longer than a .NET string can be.</exception>
    public static double NumberOf(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int => value.IntValue,
        MillerValueKind.Float => value.FloatValue,
        _ => throw new VerbStoppedException($"mlr: couldn't parse \"{MillerValueString.Of(value)}\" as number."),
    };
}
