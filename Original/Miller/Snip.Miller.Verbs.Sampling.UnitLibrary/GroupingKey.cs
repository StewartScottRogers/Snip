namespace Snip.Miller.Verbs.Sampling;

/// <summary>Tells which group a record is in, as Miller's <c>GetSelectedValuesJoined</c>: the texts of its group-by fields, joined by commas.</summary>
/// <param name="fieldNames">The group-by field names; with none, every record is in one group.</param>
/// <param name="jsonStringify">The DSL's <c>json_stringify</c> with two arguments, which writes a map or an array as mlr does.</param>
internal sealed class GroupingKey(IReadOnlyList<string> fieldNames, VerbBuiltInFunction jsonStringify)
{
    private static readonly MillerValue MultipleLines = MillerValue.FromBoolean(true);

    /// <summary>Gives a record's group.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The group's key, or <see langword="null"/> when the record lacks one of the fields and so is in no group.</returns>
    public string? Of(MillerMap record) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => this.Text(record.Get(name)))) : null;

    private string Text(MillerValue value) =>
        (value.Kind is MillerValueKind.Map or MillerValueKind.Array ? jsonStringify(value, MultipleLines) : value).OutputText;
}
