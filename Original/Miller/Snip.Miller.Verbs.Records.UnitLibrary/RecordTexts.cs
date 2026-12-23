namespace Snip.Miller.Verbs.Records;

/// <summary>
/// The texts mlr groups and matches records by (<c>pkg/mlrval/mlrmap_accessors.go</c>, <c>mlrmap_print.go</c>). A map or
/// an array in a field takes the text the DSL's <c>string</c> function gives it, which is JSON over several lines.
/// </summary>
/// <param name="surroundings">Where the DSL's <c>string</c> function is found.</param>
internal sealed class RecordTexts(VerbSurroundings surroundings)
{
    private readonly VerbBuiltInFunction toText = surroundings.FindFunction("string", 1);

    /// <summary>Joins the named fields' texts with commas, as Go's <c>GetSelectedValuesJoined</c>.</summary>
    /// <param name="record">The record.</param>
    /// <param name="fieldNames">The names; none give the empty text.</param>
    /// <returns>The text, or <see langword="null"/> when the record lacks one of the fields.</returns>
    public string? JoinSelected(MillerMap record, IReadOnlyList<string> fieldNames) =>
        fieldNames.All(record.Contains) ? string.Join(',', fieldNames.Select(name => this.TextOf(record.Get(name)))) : null;

    /// <summary>Writes the record as <c>a=1,b=2</c>, whatever the main options' separators are, as Go's <c>ToDKVPString</c>.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text.</returns>
    public string NamesAndValues(MillerMap record) =>
        string.Join(',', record.Select(field => $"{field.Key}={this.TextOf(field.Value)}"));

    /// <summary>Writes the record's values as <c>1,2</c>: Go's <c>ToNIDXString</c> joins them with commas, not spaces.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text.</returns>
    public string Values(MillerMap record) => string.Join(',', record.Select(field => this.TextOf(field.Value)));

    private string TextOf(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? this.toText(value).OutputText : value.OutputText;
}
