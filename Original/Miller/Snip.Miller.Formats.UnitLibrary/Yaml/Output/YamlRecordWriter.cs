using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Writes YAML as mlr 6.24.0 does: with list wrap, one document that is a list of the records, written at the end of the
/// stream, <c>[]</c> with no records; without it, a document for each record, <c>---</c> between them, and nothing with no records.
/// </summary>
public sealed class YamlRecordWriter : IRecordWriter
{
    private readonly bool listWrap;
    private StringBuilder heldList = new();
    private YamlEmitter? listEmitter;
    private bool wroteDocument;

    /// <summary>Initializes a new instance of the <see cref="YamlRecordWriter"/> class.</summary>
    /// <param name="listWrap">Whether the records are items of one list (<c>--yarray</c>, the default) rather than documents (<c>--no-yarray</c>).</param>
    public YamlRecordWriter(bool listWrap) => this.listWrap = listWrap;

    /// <inheritdoc/>
    /// <exception cref="MillerFormatException">mlr cannot write a text in the record.</exception>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        if (this.listWrap)
        {
            this.listEmitter ??= new YamlEmitter(this.heldList);
            this.listEmitter.WriteListItem(record);
            return;
        }

        output.Write(this.wroteDocument ? "---\n" : string.Empty);
        this.wroteDocument = true;
        StringBuilder document = new();
        YamlEmitter emitter = new(document);
        emitter.WriteDocument(record);
        emitter.EndDocument();
        output.Write(document);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (!this.listWrap)
        {
            return;
        }

        if (this.listEmitter is null)
        {
            this.listEmitter = new YamlEmitter(this.heldList);
            this.listEmitter.WriteEmptyList();
        }

        this.listEmitter.EndDocument();
        output.Write(this.heldList);
        this.heldList = new StringBuilder();
        this.listEmitter = null;
    }
}
