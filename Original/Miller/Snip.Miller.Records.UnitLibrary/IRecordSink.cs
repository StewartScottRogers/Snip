namespace Snip.Miller.Records;

/// <summary>Where a record transformer sends the records it emits: the next verb in the chain, or the writer.</summary>
public interface IRecordSink
{
    /// <summary>Receives one emitted record.</summary>
    /// <param name="record">The record; the sink owns it from now on.</param>
    void Emit(MillerMap record);
}
