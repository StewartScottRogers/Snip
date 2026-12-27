using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Reads JSON Lines as mlr 6.24.0 does, which is exactly as it reads JSON: measured, an object may span lines,
/// several may share one, and a top-level array of objects is read too.
/// </summary>
public sealed class JsonLinesRecordReader : IListReadingRecordReader
{
    private readonly JsonRecordReader json;

    /// <summary>Initializes a new instance of the <see cref="JsonLinesRecordReader"/> class.</summary>
    /// <param name="options">The reader options; only the comment handling and prefix, and the size of a batch, apply.</param>
    public JsonLinesRecordReader(RecordReaderOptions options) => this.json = new JsonRecordReader(options, new JsonListInput());

    /// <inheritdoc/>
    public bool HasReadList => this.json.HasReadList;

    /// <inheritdoc/>
    public int LostRecordCount => this.json.LostRecordCount;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.json.ReadRecords(input, commentOutput);
}
