using Snip.Miller.Records;
using Snip.Miller.Verbs.Output;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// The transformer of <c>tee</c> or <c>split</c> in a chain. It needs every record of the input, whatever the verbs after
/// it ignore (<see cref="MillerChain.IgnoresFurtherRecords"/>), and its failure ends the run as mlr 6.24.0 ends it.
/// </summary>
/// <param name="transformer">The verb's own transformer.</param>
internal sealed class OutputVerbTransformer(IRecordTransformer transformer) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        try
        {
            transformer.TransformRecord(record, context, sink);
        }
        catch (OutputVerbStoppedException exception)
        {
            throw Stop(exception);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        try
        {
            transformer.EndOfStream(context, sink);
        }
        catch (OutputVerbStoppedException exception)
        {
            throw Stop(exception);
        }
    }

    private static MillerStopException Stop(OutputVerbStoppedException exception) =>
        new(exception.StandardErrorText, exception) { ExitCode = exception.ExitCode, EndsLaterVerbs = exception.ExitCode == 1 };
}
