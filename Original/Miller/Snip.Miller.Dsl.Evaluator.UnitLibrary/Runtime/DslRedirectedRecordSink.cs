namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>Where a redirected <c>emit</c>, <c>emitp</c> or <c>emitf</c> sends its records in place of the record stream.</summary>
/// <param name="write">Writes one record to the redirect's target.</param>
internal sealed class DslRedirectedRecordSink(Action<MillerMap> write) : IRecordSink
{
    /// <inheritdoc/>
    public void Emit(MillerMap record) => write(record);
}
