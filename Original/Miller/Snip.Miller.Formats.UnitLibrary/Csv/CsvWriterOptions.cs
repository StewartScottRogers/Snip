namespace Snip.Miller.Formats.Csv;

/// <summary>The options only the CSV and CSV-lite writers take.</summary>
public sealed record CsvWriterOptions
{
    /// <summary>Gets whether the header line is left out (<c>--headerless-csv-output</c>, <c>--ho</c>).</summary>
    public bool HeaderlessOutput { get; init; }

    /// <summary>Gets whether every field, header and empty values included, is written in double quotes (<c>--quote-all</c>); CSV-lite never quotes, so only CSV reads it.</summary>
    public bool QuoteAll { get; init; }
}
