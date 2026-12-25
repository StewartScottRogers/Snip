using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Writes JSON Lines as mlr 6.24.0 does: each record as one JSON object on one line, then a line feed; measured,
/// <c>--jvstack</c> and <c>--jlistwrap</c> change nothing here, and <c>--jvquoteall</c> still quotes every scalar.
/// </summary>
public sealed class JsonLinesRecordWriter : IRecordWriter
{
    private readonly JsonValueWriter values;

    /// <summary>Initializes a new instance of the <see cref="JsonLinesRecordWriter"/> class.</summary>
    /// <param name="quoteAll">Whether every scalar is written as a quoted string (<c>--jvquoteall</c>).</param>
    /// <param name="fieldText">What each key and scalar is passed through just before it is written; unchanged when not given.</param>
    public JsonLinesRecordWriter(bool quoteAll, FieldTextStyle? fieldText = null) => this.values = new JsonValueWriter(quoteAll, fieldText ?? FieldTextStyle.Unchanged);

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        this.values.ThrowIfNotWritable(record);
        this.values.WriteRecord(record, stacked: false, output);
        output.Write('\n');
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }
}
