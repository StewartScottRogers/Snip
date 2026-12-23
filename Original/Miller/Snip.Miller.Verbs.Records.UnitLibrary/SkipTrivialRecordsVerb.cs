namespace Snip.Miller.Verbs.Records;

/// <summary>
/// mlr 6.24.0's <c>skip-trivial-records</c>: its usage and its catalogue entry
/// (<c>pkg/transformers/skip_trivial_records.go</c>). In mlr the verb also makes the CSV and TSV readers skip a line of
/// empty fields that is not as long as the header; here that line still stops the run.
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
        FlaglessVerb.Entry("skip-trivial-records", Usage, _ => new FilteringTransformer(record => record.Any(field => HasText(field.Value))));

    // A map or an array has text even when it is empty: {} or [].
    private static bool HasText(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array || value.OutputText.Length > 0;
}
