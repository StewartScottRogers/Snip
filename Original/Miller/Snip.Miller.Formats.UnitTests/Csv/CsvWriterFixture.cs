using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;

namespace Snip.Miller.Formats.Csv;

/// <summary>The JSON Lines inputs the CSV and CSV-lite writer tests share, and a way to write them with a writer.</summary>
internal static class CsvWriterFixture
{
    /// <summary>Gets records whose names change in every way: reordered, renamed, longer, shorter, then values that need quoting.</summary>
    public static string SchemaChanges { get; } =
        "{\"a\":1,\"b\":2}\n{\"b\":3,\"a\":4}\n{\"x\":5,\"y\":6}\n{\"x\":7,\"y\":8,\"z\":9}\n{\"x\":1}\n{}\n{\"s\":\" lead\",\"t\":\"q\\\"x\",\"u\":\"l\\nf\",\"v\":\"c\\rr\",\"w\":\"\",\"k y\":\"tab\\tx\"}\n";

    /// <summary>Gets one record whose values need quoting in every way CSV quotes.</summary>
    public static string Quoting { get; } = "{\"s\":\" lead\",\"t\":\"q\\\"x\",\"u\":\"l\\nf\",\"v\":\"c\\rr\",\"w\":\"\",\"k y\":\"tab\\tx\",\"n\":1}\n";

    /// <summary>Gets records with the header's names, then fewer, then more.</summary>
    public static string Unsparsify { get; } = "{\"a\":1,\"b\":2}\n{\"a\":3}\n{\"a\":4,\"b\":5,\"c\":6}\n";

    /// <summary>Reads JSON Lines and writes every record with the writer.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="input">The JSON Lines text.</param>
    /// <returns>The written text.</returns>
    public static string Write(IRecordWriter writer, string input)
    {
        (string records, _) = RoundTrip.Run(new JsonLinesRecordReader(new RecordReaderOptions()), writer, input);
        return records;
    }
}
