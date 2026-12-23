namespace Snip.Miller.Verbs.Records;

/// <summary>Drops every record, and warns once for each file name in which a field's name is empty.</summary>
/// <param name="standardError">Where the warnings go.</param>
internal sealed class CheckTransformer(TextWriter standardError) : IRecordTransformer
{
    private readonly HashSet<string> warnedFileNames = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(context);
        if (record.Contains(string.Empty) && this.warnedFileNames.Add(context.FileName))
        {
            standardError.Write($"mlr: warning: empty-string key at filename {context.FileName} record number {context.RecordNumber}\n");
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
