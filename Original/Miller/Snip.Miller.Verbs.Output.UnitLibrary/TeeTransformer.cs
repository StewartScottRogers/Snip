namespace Snip.Miller.Verbs.Output;

/// <summary>mlr 6.24.0's <c>tee</c>: writes every record to one file or command and passes it on.</summary>
/// <param name="output">The open file or command.</param>
/// <param name="shownTarget">The file or command as mlr's errors show it: <c>&gt; x</c>, <c>&gt;&gt; x</c> or <c>| command</c>.</param>
internal sealed class TeeTransformer(IVerbRecordOutput output, string shownTarget) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        try
        {
            // The writer may hold the record, and a later verb may change it.
            output.Write(record.Copy());
        }
        catch (FormatException exception)
        {
            throw new OutputVerbStoppedException($"mlr: error writing to tee \"{shownTarget}\":\n{exception.Message}\n", exception);
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        try
        {
            output.Close();
        }
        catch (IOException exception)
        {
            throw new OutputVerbStoppedException($"mlr: error closing tee \"{shownTarget}\":\n{exception.Message}\n", exception);
        }
    }
}
