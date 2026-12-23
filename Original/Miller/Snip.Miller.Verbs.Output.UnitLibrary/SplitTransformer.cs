namespace Snip.Miller.Verbs.Output;

/// <summary>mlr 6.24.0's <c>split</c>: writes each record to one of several files, and passes it on only with <c>-v</c>.</summary>
/// <param name="writer">Decides on the file and writes to it.</param>
/// <param name="passesRecordsOn">Whether the records go on down the chain too.</param>
internal sealed class SplitTransformer(ISplitWriter writer, bool passesRecordsOn) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        try
        {
            // The writer may hold the record, and a later verb may change it.
            writer.Write(passesRecordsOn ? record.Copy() : record);
        }
        catch (Exception exception) when (exception is IOException or FormatException)
        {
            throw new OutputVerbStoppedException($"mlr: {exception.Message}\n", exception);
        }

        if (passesRecordsOn)
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink) => writer.Close();
}
