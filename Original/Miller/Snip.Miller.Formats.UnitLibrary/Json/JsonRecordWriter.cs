using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Writes JSON as mlr 6.24.0 does: with list wrap, <c>[</c>, the records joined by <c>,</c> and a line feed, then
/// <c>]</c>, and with no records <c>[</c> and <c>]</c> only when the input held a top-level array; without list
/// wrap, each record followed by a line feed.
/// </summary>
public sealed class JsonRecordWriter : IRecordWriter
{
    private readonly JsonWriterOptions options;
    private readonly JsonListInput listInput;
    private readonly JsonValueWriter values;
    private bool wroteAny;

    /// <summary>Initializes a new instance of the <see cref="JsonRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="listInput">Whether the JSON input held a top-level array, as its reader marked it; read at the end of the stream.</param>
    /// <param name="fieldText">What each key and scalar is passed through just before it is written; unchanged when not given.</param>
    public JsonRecordWriter(JsonWriterOptions options, JsonListInput listInput, FieldTextStyle? fieldText = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(listInput);
        this.options = options;
        this.listInput = listInput;
        this.values = new JsonValueWriter(options.QuoteAll, fieldText ?? FieldTextStyle.Unchanged);
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        if (this.options.ListWrap && !this.wroteAny)
        {
            output.Write("[\n");
        }

        this.values.ThrowIfNotWritable(record);
        if (this.options.ListWrap && this.wroteAny)
        {
            output.Write(",\n");
        }

        this.values.WriteRecord(record, this.options.VerticalStack, output);
        if (!this.options.ListWrap)
        {
            output.Write('\n');
        }

        this.wroteAny = true;
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (!this.options.ListWrap)
        {
            return;
        }

        if (this.wroteAny)
        {
            output.Write("\n]\n");
        }
        else if (this.listInput.WasSeen)
        {
            output.Write("[\n]\n");
        }
    }
}
