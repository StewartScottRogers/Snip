namespace Snip.Miller.Records;

/// <summary>Where a record sits in Miller's input stream: the context a record transformer sees.</summary>
public sealed record RecordContext
{
    /// <summary>Gets the record's number across all input, from 1 (Miller's <c>NR</c>).</summary>
    public required long RecordNumber { get; init; }

    /// <summary>Gets the record's number within its file, from 1 (Miller's <c>FNR</c>).</summary>
    public required long FileRecordNumber { get; init; }

    /// <summary>Gets the name of the file the record came from, <c>(stdin)</c> for standard input (Miller's <c>FILENAME</c>).</summary>
    public required string FileName { get; init; }

    /// <summary>Gets the file's number among the inputs, from 1 (Miller's <c>FILENUM</c>).</summary>
    public required long FileNumber { get; init; }

    /// <summary>
    /// Gets the field names of the header line the record was read under (CSV, TSV, PPRINT and
    /// markdown, implicit headers included), or <see langword="null"/> for a format without one;
    /// <c>unsparsify --from-header</c> and <c>--only-header</c> read it.
    /// </summary>
    public IReadOnlyList<string>? HeaderFieldNames { get; init; }
}
