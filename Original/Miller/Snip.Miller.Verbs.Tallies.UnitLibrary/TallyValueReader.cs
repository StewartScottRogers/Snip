namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Reads field values as these verbs' Go code does: a value's text (<c>String()</c>), the grouping key of several
/// fields (<c>GetSelectedValuesJoined</c>), and a number or the end of the run (<c>GetNumericToFloatValueOrDie</c>).
/// </summary>
/// <param name="surroundings">Where the DSL's <c>json_stringify</c> comes from, which writes maps and arrays.</param>
internal sealed class TallyValueReader(VerbSurroundings surroundings)
{
    private readonly VerbBuiltInFunction jsonStringify = surroundings.FindFunction("json_stringify", 2);

    /// <summary>Gets a value's text: a map or an array as JSON over several lines, any other value as it prints.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public string TextOf(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? this.jsonStringify(value, MillerValue.True).OutputText : value.OutputText;

    /// <summary>Joins the texts of a record's named fields with commas.</summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldNames">The field names; none gives the empty key.</param>
    /// <returns>The key, or <see langword="null"/> when the record lacks one of the fields.</returns>
    public string? GroupingKeyOf(MillerMap record, IReadOnlyList<string> fieldNames) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => this.TextOf(record.Get(name)))) : null;

    /// <summary>Gets a number as a float.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The float.</returns>
    /// <exception cref="VerbStoppedException">The value is not a number; mlr's message has no newline at its end.</exception>
    public double NumberOf(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int => value.IntValue,
        MillerValueKind.Float => value.FloatValue,
        _ => throw new VerbStoppedException($"mlr: couldn't parse \"{this.TextOf(value)}\" as number."),
    };
}
