namespace Snip.Miller.Verbs.Fields;

/// <summary>Holds every record until the end, then emits each, with its own context, without the fields that were empty in all of them.</summary>
internal sealed class RemoveEmptyColumnsTransformer : IRecordTransformer
{
    private readonly List<(MillerMap Record, RecordContext Context)> held = [];
    private readonly HashSet<string> filledNames = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        this.held.Add((record, context));
        this.filledNames.UnionWith(record.Where(field => field.Value.Kind != MillerValueKind.Empty).Select(field => field.Key));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach ((MillerMap record, RecordContext ownContext) in this.held)
        {
            MillerMap kept = new();
            foreach ((string name, MillerValue value) in record.Where(field => this.filledNames.Contains(field.Key)))
            {
                kept.Put(name, value);
            }

            sink.Emit(kept, ownContext);
        }
    }
}
