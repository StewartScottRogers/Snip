namespace Snip.Miller.Formats.Csv;

/// <summary>The options only the CSV and CSV-lite readers take.</summary>
public sealed record CsvReaderOptions
{
    /// <summary>Gets whether the first line is data and the fields are named 1, 2, 3... (<c>--implicit-csv-header</c>, <c>--headerless-csv-input</c>, <c>--hi</c>).</summary>
    public bool ImplicitHeader { get; init; }

    /// <summary>Gets whether a data line may have fewer or more fields than the header (<c>--allow-ragged-csv-input</c>, <c>--ragged</c>): CSV leaves a missing field out and CSV-lite gives it an empty value; an extra field is named by its position from 1.</summary>
    public bool AllowRaggedInput { get; init; }

    /// <summary>Gets whether a quote may appear in an unquoted field and a lone quote inside a quoted field (<c>--lazy-quotes</c>); CSV-lite does not parse quotes, so only CSV reads it.</summary>
    public bool LazyQuotes { get; init; }

    /// <summary>Gets whether white space at the start of every field is dropped, before the check for an opening quote (<c>--csv-trim-leading-space</c>); only CSV reads it, as CSV-lite keeps the space.</summary>
    public bool TrimLeadingSpace { get; init; }
}
