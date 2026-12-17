namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// The keyword arguments a caller passes to CPython's <c>csv.reader</c> or <c>csv.writer</c>, or the
/// attributes of a sniffed dialect. A <see langword="null"/> property was not given, so
/// <see cref="CsvDialect.Create"/> takes CPython's default for it.
/// </summary>
public sealed record CsvDialectOptions
{
    /// <summary>Gets the <c>delimiter</c>: one character; default <c>,</c>.</summary>
    public string? Delimiter { get; init; }

    /// <summary>Gets <c>doublequote</c>: whether a quote character inside a quoted field is doubled; default true.</summary>
    public bool? DoubleQuote { get; init; }

    /// <summary>Gets the <c>escapechar</c>: one character, or <see langword="null"/> for None (the default).</summary>
    public string? EscapeChar { get; init; }

    /// <summary>Gets the <c>lineterminator</c> the writer ends a record with; default <c>\r\n</c>.</summary>
    public string? LineTerminator { get; init; }

    /// <summary>Gets the <c>quotechar</c>: one character; default <c>"</c>. Ignored when <see cref="NoQuoteChar"/> is set.</summary>
    public string? QuoteChar { get; init; }

    /// <summary>Gets a value indicating whether <c>quotechar=None</c> was given.</summary>
    public bool NoQuoteChar { get; init; }

    /// <summary>Gets the <c>quoting</c> style; default <see cref="CsvQuoting.Minimal"/>.</summary>
    public CsvQuoting? Quoting { get; init; }

    /// <summary>Gets <c>skipinitialspace</c>: whether spaces after a delimiter are skipped; default false.</summary>
    public bool? SkipInitialSpace { get; init; }

    /// <summary>Gets <c>strict</c>: whether bad CSV raises an error; default false.</summary>
    public bool? Strict { get; init; }
}
