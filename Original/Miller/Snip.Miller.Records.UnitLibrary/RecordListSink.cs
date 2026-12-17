namespace Snip.Miller.Records;

/// <summary>A record sink that keeps every emitted record in a list, in order.</summary>
public sealed class RecordListSink : IRecordSink
{
    private readonly List<MillerMap> records = [];

    /// <summary>Gets the records emitted so far, in order.</summary>
    public IReadOnlyList<MillerMap> Records => this.records;

    /// <inheritdoc/>
    public void Emit(MillerMap record)
    {
        ArgumentNullException.ThrowIfNull(record);
        this.records.Add(record);
    }
}
