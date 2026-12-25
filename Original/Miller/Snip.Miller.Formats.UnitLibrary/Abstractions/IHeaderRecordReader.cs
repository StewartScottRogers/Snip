namespace Snip.Miller.Formats.Abstractions;

/// <summary>Reads a format whose records are read under a header line: CSV, CSV-lite, TSV, PPRINT, box and Markdown.</summary>
public interface IHeaderRecordReader : IRecordReader
{
    /// <summary>
    /// Gets the field names of the last header line read so far, or its positions 1, 2, 3... with an implicit header: when a record has just been
    /// read, the header it was read under, and at the end of the input that of a header line without records too. It is <see langword="null"/>
    /// before the first one. Every record under one header sees the same list, which nothing changes.
    /// </summary>
    IReadOnlyList<string>? HeaderFieldNames { get; }
}
