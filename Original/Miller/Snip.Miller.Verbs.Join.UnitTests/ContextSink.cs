using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// Notes the context the next verb sees with each emitted record, that of the record's own or else <see cref="Current"/>, as
/// <c>then put -q 'print NR.":".FNR.":".FILENAME.":".FILENUM'</c> prints it.
/// </summary>
internal sealed class ContextSink : IRecordSink
{
    /// <summary>Gets or sets the context the verb is being given.</summary>
    public RecordContext Current { get; set; } = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    /// <summary>Gets the contexts so far.</summary>
    public List<string> Contexts { get; } = [];

    /// <summary>Gets the header each context gives, its names joined with commas, or an empty text for none.</summary>
    public List<string> Headers { get; } = [];

    /// <inheritdoc/>
    public void Emit(MillerMap record) => this.Emit(record, this.Current);

    /// <inheritdoc/>
    public void Emit(MillerMap record, RecordContext context)
    {
        this.Contexts.Add($"{context.RecordNumber}:{context.FileRecordNumber}:{context.FileName}:{context.FileNumber}");
        this.Headers.Add(string.Join(',', context.HeaderFieldNames ?? []));
    }
}
