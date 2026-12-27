using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Flatten;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// The end of the chain: each record is auto-flattened for an output format without nesting, or auto-unflattened for
/// JSON output from non-JSON input unless the last verb is <c>flatten</c>, as mlr 6.24.0 decides, then written to the held output.
/// </summary>
internal sealed class MillerWriterSink : IRecordSink
{
    private static readonly RecordContext BeforeTheInput = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    private readonly IRecordWriter writer;
    private readonly MillerOutput output;
    private readonly string? flattenSeparator;
    private readonly RecordUnflattener? unflattener;
    private readonly MillerCollectionText? collectionText;
    private readonly bool failsOnDataError;

    /// <summary>Initializes a new instance of the <see cref="MillerWriterSink"/> class.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="options">The main options.</param>
    /// <param name="output">Where the records go; unflatten's warnings go to its standard error.</param>
    /// <param name="collectionText">Writes map and array fields as JSON text for formats without nesting.</param>
    /// <param name="lastVerbIsFlatten">Whether the chain's last verb is <c>flatten</c>, whose fields are then not unflattened.</param>
    public MillerWriterSink(IRecordWriter writer, MillerOptions options, MillerOutput output, MillerCollectionText collectionText, bool lastVerbIsFlatten = false)
    {
        this.writer = writer;
        this.output = output;
        MillerWriterOptions writerOptions = options.Writer;
        string outputFormat = writerOptions.OutputFileFormat;
        bool nests = !AutoFlattenRule.Flattens(outputFormat, autoFlatten: true);
        this.flattenSeparator = AutoFlattenRule.Flattens(outputFormat, writerOptions.AutoFlatten) ? writerOptions.FlattenSeparator : null;
        this.unflattener = !lastVerbIsFlatten && AutoFlattenRule.Unflattens(options.Reader.InputFileFormat, outputFormat, writerOptions.AutoUnflatten)
            ? new RecordUnflattener(writerOptions.FlattenSeparator, output.Error, output.WarnedUnflattenNames)
            : null;
        this.collectionText = nests ? null : collectionText;
        this.failsOnDataError = writerOptions.FailOnDataError;
    }

    /// <inheritdoc/>
    public void Emit(MillerMap record) => this.Emit(record, BeforeTheInput);

    /// <summary>Writes a record, or with <c>-x</c> ends the output at one with a field that holds an error.</summary>
    /// <param name="record">The record.</param>
    /// <param name="context">Where it sits in the input, which the error names.</param>
    /// <exception cref="MillerStopException">A field holds an error, or the format cannot take the record.</exception>
    public void Emit(MillerMap record, RecordContext context)
    {
        MillerMap written = this.Shape(record);
        if (this.failsOnDataError && MillerDataErrorCheck.Find(written, context) is MillerStopException dataError)
        {
            this.output.EndHeld();
            throw dataError;
        }

        try
        {
            this.writer.WriteRecord(this.collectionText?.Render(written) ?? written, this.output.Held);
        }
        catch (MillerFormatException exception) when (!exception.StopsTheRunAtOnce)
        {
            // mlr has run the whole batch through the verbs by now, so what they write elsewhere still comes; the writer takes nothing more.
            this.output.EndHeld();
            throw new MillerStopException(exception.Message + "\n", exception) { IsDataError = true };
        }
    }

    /// <summary>Flattens or unflattens a record as the output format needs it.</summary>
    private MillerMap Shape(MillerMap record)
    {
        MillerMap flat = this.flattenSeparator is null ? record : RecordFlattener.Flatten(record, this.flattenSeparator);
        return this.unflattener?.Unflatten(flat) ?? flat;
    }
}
