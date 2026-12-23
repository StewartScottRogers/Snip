using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Flatten;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// The end of the chain: each record is auto-flattened for an output format without nesting, or auto-unflattened for
/// JSON output from non-JSON input, as mlr 6.24.0 decides, then written to the held output.
/// </summary>
internal sealed class MillerWriterSink : IRecordSink
{
    private readonly IRecordWriter writer;
    private readonly MillerOutput output;
    private readonly string? flattenSeparator;
    private readonly RecordUnflattener? unflattener;
    private readonly MillerCollectionText? collectionText;

    /// <summary>Initializes a new instance of the <see cref="MillerWriterSink"/> class.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="options">The main options.</param>
    /// <param name="output">Where the records go; unflatten's warnings go to its standard error.</param>
    /// <param name="collectionText">Writes map and array fields as JSON text for formats without nesting.</param>
    public MillerWriterSink(IRecordWriter writer, MillerOptions options, MillerOutput output, MillerCollectionText collectionText)
    {
        this.writer = writer;
        this.output = output;
        MillerWriterOptions writerOptions = options.Writer;
        string outputFormat = writerOptions.OutputFileFormat;
        bool nests = !AutoFlattenRule.Flattens(outputFormat, autoFlatten: true);
        this.flattenSeparator = AutoFlattenRule.Flattens(outputFormat, writerOptions.AutoFlatten) ? writerOptions.FlattenSeparator : null;
        this.unflattener = AutoFlattenRule.Unflattens(options.Reader.InputFileFormat, outputFormat, writerOptions.AutoUnflatten)
            ? new RecordUnflattener(writerOptions.FlattenSeparator, output.Error, output.WarnedUnflattenNames)
            : null;
        this.collectionText = nests ? null : collectionText;
    }

    /// <inheritdoc/>
    public void Emit(MillerMap record)
    {
        MillerMap written = this.flattenSeparator is null ? record : RecordFlattener.Flatten(record, this.flattenSeparator);
        written = this.unflattener?.Unflatten(written) ?? written;
        written = this.collectionText?.Render(written) ?? written;
        this.writer.WriteRecord(written, this.output.Held);
        this.output.WriteHeldWhenLarge();
    }
}
