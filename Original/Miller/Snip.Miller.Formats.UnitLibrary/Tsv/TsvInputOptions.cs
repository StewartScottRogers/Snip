namespace Snip.Miller.Formats.Tsv;

/// <summary>The TSV reader's own options, beside the main <see cref="Abstractions.RecordReaderOptions"/>.</summary>
public sealed record TsvInputOptions
{
    /// <summary>Gets whether the first line is data and the fields are named 1, 2, 3... (<c>--implicit-tsv-header</c>, <c>--implicit-csv-header</c>, <c>--hi</c>); empty lines are then skipped.</summary>
    public bool ImplicitHeader { get; init; }

    /// <summary>Gets whether a data line may have fewer fields than the header, the rest filled with empty values, or more, the extras named by their position from 1 (<c>--allow-ragged-csv-input</c>), rather than failing.</summary>
    public bool AllowRaggedInput { get; init; }

    /// <summary>Gets whether a data line that is not as long as the header is passed over when all its fields are empty, rather than failing (the verb <c>skip-trivial-records</c>); ragged input reads such a line as a record, and under an implicit header it always fails.</summary>
    public bool SkipTrivialLines { get; init; }
}
