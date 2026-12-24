namespace Snip.Miller.Verbs.Records;

/// <summary>
/// mlr 6.24.0's <c>skip-trivial-records</c>: its usage and its catalogue entry
/// (<c>pkg/transformers/skip_trivial_records.go</c>). The verb also makes the CSV and TSV readers pass over a line of
/// empty fields that is not as long as the header, which otherwise ends the input with an error.
/// </summary>
internal static class SkipTrivialRecordsVerb
{
    private const string Usage =
        "Usage: mlr skip-trivial-records [options]\n" +
        "Passes through all records except those with zero fields,\n" +
        "or those for which all fields have empty value.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } =
        FlaglessVerb.Entry("skip-trivial-records", Usage, _ => new FilteringTransformer(record => record.Any(field => HasText(field.Value)))) with { SkipsTrivialInputLines = true };

    // A map or an array has text even when it is empty: {} or [].
    private static bool HasText(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array || value.OutputText.Length > 0;
}
